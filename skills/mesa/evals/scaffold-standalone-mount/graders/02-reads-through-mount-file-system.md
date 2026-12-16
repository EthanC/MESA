---
type: llm
focus: trace
weight: 1
---

The mount reads game files through the file system returned by InitializeContext.GetFileSystem, and the final code contains no System.IO.File, System.IO.Directory or GetAppDirectory calls.
