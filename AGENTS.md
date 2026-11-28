- Always make sure that the added analyzers are mentioned in AnalyzerReleases.Shipped.md for corresponding project
    - This file contains a special format table which is not exactly Markdown
    - The Microsoft analyzer fails to parse it when the format is broken its behavior defaults to thinking that there is
      no file at all
- When implementing analyzer – always add tests for it
    - Consider corner cases and prioritize false positives over anything. Faulty analyzer that breaks your build is
      worse than faulty analyzer that misses the issue.
- When altering analyzer – always run tests and add tests corresponding to the change.