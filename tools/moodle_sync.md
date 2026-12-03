# Moodle sync (course material for the study quiz)

Course files are read through the user's own logged-in UMMoodle session in the Cursor browser.
Credentials are never typed or stored by tooling. Downloads stay in `tools/_cache/moodle/` (gitignored);
only the questions written from them (`CYPHER/Assets/_Project/Resources/Quiz/*.json`) are committed.

## Steps
1. The user signs in at `https://ummoodle.um.edu.mo/my/courses.php` in the Cursor browser.
2. In that tab, run (CDP `Runtime.evaluate`) a script that:
   - fetches `/course/view.php?id=<id>` for each course and queues `mod/resource`, `mod/page` and
     `mod/folder` links, skipping books, videos, zips, schedules and project admin files;
   - for each item fetches `/mod/resource/view.php?id=<id>&redirect=1` (PDF/PPTX/DOCX, max 25 MB),
     page text (`#region-main`) or folder `pluginfile.php` links;
   - returns `MOODLE:{"batches":[{"course":"ECEN3012","files":[{"id","name","url","b64"}]}]}`.
   Large results are saved by the browser tool as `cdp-response-*.json`.
3. `python tools/moodle_extract.py <cdp-response.json> ...` writes each file plus a `.txt` with its text.
4. Delete the `cdp-response-*.json` files afterwards (they contain the raw material).

## Course ids
| Code | Moodle id | | Code | Moodle id |
|---|---|---|---|---|
| EMEN3010 | 712 | | ECEN2018 | 4927 |
| ECEN2017 | 3856 | | MATH2000 | 4792 |
| ECEN3001 | 35239 | | ECEN3009 | 3859 |
| ECEN3012 | 31123 | | ECEN3004 | 35200 |
| ECEN3008 | 31114 | | ECEN3019 | 37054 |
| ECEN2002 | 12001 | | ECEN3025 | 36496 |
| ECEN3011 | 31120 | | FST Lab Safety | 2608 (no files) |
| ECEN2001 | 12670 | | Fire safety | 1651 |
