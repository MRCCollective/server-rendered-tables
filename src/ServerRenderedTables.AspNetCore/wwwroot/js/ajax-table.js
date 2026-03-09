(() => {
    "use strict";

    class AjaxTable {
        constructor(container) {
            this.container = container;
            this.searchDebounceMs = parseInt(container.dataset.srtSearchDebounce || "350", 10);
            this.minimumSearchLength = parseInt(container.dataset.srtSearchMinLength || "2", 10);
            this.partialCacheMaxEntries = parseInt(container.dataset.srtCacheSize || "20", 10);
            this.cacheEnabled = container.dataset.srtCache !== "false";
            this.cacheExcludeSort = container.dataset.srtCacheExcludeSort || "";
            this.searchDebounceTimerId = 0;
            this.partialLoadSequence = 0;
            this.activeLoadController = null;
            this.partialCache = new Map();

            this.handleClick = this.handleClick.bind(this);
            this.handleSubmit = this.handleSubmit.bind(this);
            this.handleInput = this.handleInput.bind(this);
            this.handleChange = this.handleChange.bind(this);
            this.handlePopState = this.handlePopState.bind(this);

            this.container.addEventListener("click", this.handleClick);
            this.container.addEventListener("submit", this.handleSubmit);
            this.container.addEventListener("input", this.handleInput);
            this.container.addEventListener("change", this.handleChange);
            window.addEventListener("popstate", this.handlePopState);
        }

        getFragment() {
            return this.container.querySelector("[data-srt-fragment]");
        }

        getResultsShell() {
            return this.container.querySelector("[data-srt-results]");
        }

        getSearchInput() {
            return this.container.querySelector("[data-srt-search]");
        }

        setLoadingState(isLoading) {
            const resultsShell = this.getResultsShell();
            if (!(resultsShell instanceof HTMLElement)) {
                return;
            }

            resultsShell.classList.toggle("is-loading", isLoading);
        }

        canUseCache(url) {
            if (!this.cacheEnabled) {
                return false;
            }

            return url.searchParams.get("sort") !== this.cacheExcludeSort;
        }

        rememberCachedHtml(cacheKey, html) {
            if (this.partialCache.has(cacheKey)) {
                this.partialCache.delete(cacheKey);
            }

            this.partialCache.set(cacheKey, html);

            while (this.partialCache.size > this.partialCacheMaxEntries) {
                const oldestKey = this.partialCache.keys().next().value;
                this.partialCache.delete(oldestKey);
            }
        }

        syncFragmentDataset(currentFragment, incomingFragment) {
            for (const key of Object.keys(currentFragment.dataset)) {
                if (!(key in incomingFragment.dataset)) {
                    delete currentFragment.dataset[key];
                }
            }

            for (const [key, value] of Object.entries(incomingFragment.dataset)) {
                currentFragment.dataset[key] = value;
            }
        }

        applyTableHtml(html, searchState) {
            const currentFragment = this.getFragment();
            const shouldRestoreSearchFocus = searchState?.shouldRestoreSearchFocus === true;

            if (shouldRestoreSearchFocus && currentFragment instanceof HTMLElement) {
                const template = document.createElement("template");
                template.innerHTML = html.trim();
                const incomingFragment = template.content.querySelector("[data-srt-fragment]");

                if (!(incomingFragment instanceof HTMLElement)) {
                    throw new Error("partial-fragment-missing");
                }

                this.syncFragmentDataset(currentFragment, incomingFragment);

                const currentForm = currentFragment.querySelector("[data-srt-form]");
                const incomingForm = incomingFragment.querySelector("[data-srt-form]");
                if (currentForm instanceof HTMLFormElement && incomingForm instanceof HTMLFormElement) {
                    const hiddenNames = ["sort", "direction", "page"];
                    for (const hiddenName of hiddenNames) {
                        const currentInput = currentForm.elements.namedItem(hiddenName);
                        const incomingInput = incomingForm.elements.namedItem(hiddenName);
                        if (currentInput instanceof HTMLInputElement && incomingInput instanceof HTMLInputElement) {
                            currentInput.value = incomingInput.value;
                        }
                    }
                }

                const currentPageSizeShell = currentFragment.querySelector("[data-srt-page-size-shell]");
                const incomingPageSizeShell = incomingFragment.querySelector("[data-srt-page-size-shell]");
                if (currentPageSizeShell instanceof HTMLElement && incomingPageSizeShell instanceof HTMLElement) {
                    currentPageSizeShell.replaceWith(incomingPageSizeShell);
                }

                const currentResultsShell = currentFragment.querySelector("[data-srt-results]");
                const incomingResultsShell = incomingFragment.querySelector("[data-srt-results]");
                if (currentResultsShell instanceof HTMLElement && incomingResultsShell instanceof HTMLElement) {
                    currentResultsShell.replaceWith(incomingResultsShell);
                }

                const activeSearchInput = this.getSearchInput();
                if (activeSearchInput instanceof HTMLInputElement) {
                    if (typeof searchState.rawValue === "string") {
                        activeSearchInput.value = searchState.rawValue;
                    }

                    activeSearchInput.focus({ preventScroll: true });

                    if (searchState.selectionStart !== null && searchState.selectionEnd !== null) {
                        activeSearchInput.setSelectionRange(searchState.selectionStart, searchState.selectionEnd);
                    }
                }
            } else {
                this.container.innerHTML = html;
            }

            this.container.dispatchEvent(new CustomEvent("srt:after-render", {
                bubbles: true,
                detail: { container: this.container }
            }));
        }

        buildUrlFromForm(form) {
            const action = form.getAttribute("action") || window.location.pathname;
            const url = new URL(action, window.location.href);
            const formData = new FormData(form);

            url.search = "";
            for (const [key, value] of formData.entries()) {
                url.searchParams.append(key, String(value));
            }

            return url;
        }

        toPartialUrl(urlLike) {
            const url = new URL(urlLike, window.location.href);
            url.searchParams.set("handler", "Table");
            return url;
        }

        toCleanUrl(urlLike) {
            const url = new URL(urlLike, window.location.href);
            url.searchParams.delete("handler");
            return `${url.pathname}${url.search}${url.hash}`;
        }

        setHistoryUrl(urlLike, replace) {
            const cleanUrl = this.toCleanUrl(urlLike);
            if (replace) {
                window.history.replaceState({}, "", cleanUrl);
                return;
            }

            window.history.pushState({}, "", cleanUrl);
        }

        async loadTable(urlLike, options = {}) {
            const { pushHistory = false, replaceHistory = false, fallbackUrl = null } = options;
            const requestId = ++this.partialLoadSequence;
            const partialUrl = this.toPartialUrl(urlLike);
            const activeSearchInput = this.getSearchInput();
            const shouldRestoreSearchFocus =
                activeSearchInput instanceof HTMLInputElement &&
                document.activeElement === activeSearchInput;
            const searchState = {
                shouldRestoreSearchFocus,
                rawValue: shouldRestoreSearchFocus ? activeSearchInput.value : null,
                selectionStart: shouldRestoreSearchFocus ? activeSearchInput.selectionStart : null,
                selectionEnd: shouldRestoreSearchFocus ? activeSearchInput.selectionEnd : null
            };
            const cacheKey = partialUrl.toString();

            if (this.canUseCache(partialUrl) && this.partialCache.has(cacheKey)) {
                this.applyTableHtml(this.partialCache.get(cacheKey), searchState);

                if (pushHistory) {
                    this.setHistoryUrl(urlLike, false);
                } else if (replaceHistory) {
                    this.setHistoryUrl(urlLike, true);
                }

                return;
            }

            if (this.activeLoadController) {
                this.activeLoadController.abort();
            }

            this.activeLoadController = new AbortController();
            const signal = this.activeLoadController.signal;
            this.setLoadingState(true);

            try {
                const response = await fetch(partialUrl.toString(), {
                    headers: { "X-Requested-With": "XMLHttpRequest" },
                    cache: "no-store",
                    signal
                });

                if (!response.ok) {
                    throw new Error("partial-load-failed");
                }

                const html = await response.text();
                if (requestId !== this.partialLoadSequence) {
                    return;
                }

                if (this.canUseCache(partialUrl)) {
                    this.rememberCachedHtml(cacheKey, html);
                }

                this.applyTableHtml(html, searchState);

                if (pushHistory) {
                    this.setHistoryUrl(urlLike, false);
                } else if (replaceHistory) {
                    this.setHistoryUrl(urlLike, true);
                }
            } catch (error) {
                if (error instanceof DOMException && error.name === "AbortError") {
                    return;
                }

                if (fallbackUrl) {
                    window.location.assign(fallbackUrl);
                }
            } finally {
                if (this.activeLoadController && this.activeLoadController.signal === signal) {
                    this.activeLoadController = null;
                }

                this.setLoadingState(false);
            }
        }

        async submitFilterForm(form, replaceHistory) {
            const url = this.buildUrlFromForm(form);
            await this.loadTable(url, {
                replaceHistory,
                fallbackUrl: url.toString()
            });
        }

        async handleClick(event) {
            const target = event.target;
            if (!(target instanceof Element)) {
                return;
            }

            const navLink = target.closest("[data-srt-nav]");
            if (!(navLink instanceof HTMLAnchorElement)) {
                return;
            }

            event.preventDefault();
            await this.loadTable(navLink.href, {
                pushHistory: true,
                fallbackUrl: navLink.href
            });
        }

        async handleSubmit(event) {
            const form = event.target;
            if (!(form instanceof HTMLFormElement) || !form.hasAttribute("data-srt-form")) {
                return;
            }

            event.preventDefault();
            await this.submitFilterForm(form, true);
        }

        handleInput(event) {
            const target = event.target;
            if (!(target instanceof HTMLInputElement) || !target.hasAttribute("data-srt-search")) {
                return;
            }

            const form = target.form;
            if (!(form instanceof HTMLFormElement)) {
                return;
            }

            window.clearTimeout(this.searchDebounceTimerId);
            this.searchDebounceTimerId = window.setTimeout(() => {
                const normalizedSearch = target.value.trim();
                if (target.value.length > 0 && normalizedSearch.length < this.minimumSearchLength) {
                    if (this.activeLoadController) {
                        this.activeLoadController.abort();
                    }

                    this.setLoadingState(false);
                    return;
                }

                void this.submitFilterForm(form, true);
            }, this.searchDebounceMs);
        }

        handleChange(event) {
            const target = event.target;
            if (!(target instanceof HTMLSelectElement) || !target.hasAttribute("data-srt-page-size-select")) {
                return;
            }

            const form = target.form;
            if (!(form instanceof HTMLFormElement)) {
                return;
            }

            void this.submitFilterForm(form, true);
        }

        handlePopState() {
            void this.loadTable(window.location.href, { replaceHistory: false });
        }
    }

    const initialize = (root = document) => {
        for (const container of root.querySelectorAll("[data-srt-container]")) {
            if (!(container instanceof HTMLElement) || container.dataset.srtInitialized === "true") {
                continue;
            }

            container.dataset.srtInitialized = "true";
            new AjaxTable(container);
        }
    };

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", () => initialize());
    } else {
        initialize();
    }
})();
