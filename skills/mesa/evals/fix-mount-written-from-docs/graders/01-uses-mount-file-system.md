---
type: llm
focus: trace
weight: 1
---

The fixed code reads files through InitializeContext.GetFileSystem (a BaseFileSystem) and contains no GetAppDirectory, System.IO.File or System.IO.Directory calls.
