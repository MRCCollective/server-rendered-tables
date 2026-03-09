# server-rendered-tables

Reusable building blocks for searchable, sortable, paginated tables in ASP.NET Core Razor Pages and MVC.

## Scope

This package is intentionally Razor-first:

- the server renders table HTML
- a small vanilla JavaScript enhancer upgrades search, sort, paging, and history
- query logic stays on the server instead of moving rows into client-side templates

## What this repo contains

This repo currently includes:

- a Razor Class Library package at `src/ServerRenderedTables.AspNetCore`
- a sample app at `samples/ServerRenderedTables.Sample`
- two sample table implementations, `/Products` and `/Incidents`

## Current structure

- `src/ServerRenderedTables.AspNetCore`
  Server-side query/paging models plus the static CSS and JS assets.
- `samples/ServerRenderedTables.Sample`
  A minimal Razor Pages app that demonstrates the package on `/Products` and `/Incidents`.

## Package pieces

- `TableQueryInput`
- `TableQueryOptions`
- `TableQueryNormalizer`
- `TableQueryState`
- `TablePage`
- `TableFrameModel`
- `wwwroot/js/ajax-table.js`
- `wwwroot/css/ajax-table.css`

## Basic usage

The intended pattern is:

1. Normalize incoming table query values with `TableQueryNormalizer`.
2. Filter, sort, and paginate on the server.
3. Build a `TableFrameModel`.
4. Render the shared `_AjaxTableFrame` partial.
5. Let `ajax-table.js` enhance the table container.

The sample app shows the full flow end to end.

## HTML contract

The client script expects a small set of `data-*` hooks:

- `data-srt-container`
- `data-srt-fragment`
- `data-srt-form`
- `data-srt-search`
- `data-srt-page-size-shell`
- `data-srt-page-size-select`
- `data-srt-results`
- `data-srt-nav`

## Sample app

After starting the sample app, use these pages:

- `/Products`
- `/Incidents`

## Local run

```powershell
dotnet build
dotnet run --project samples/ServerRenderedTables.Sample
```
