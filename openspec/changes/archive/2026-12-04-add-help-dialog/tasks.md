# Tasks

## 1. OpenSpec artifacts

- [x] 1.1 Create the `add-help-dialog` proposal, design, tasks, and `user-guide` delta.
- [x] 1.2 Keep the change scoped to the App UI and docs, with no Core or settings changes.

## 2. In-app guide

- [x] 2.1 Add `Ui/HelpContent.cs` with curated player-facing sections as static strings.
- [x] 2.2 Add `Ui/HelpWindow.cs` with a scrollable, resizable, centered guide window.
- [x] 2.3 Add the **Help…** tray action above **About…** and open the guide from it.
- [x] 2.4 Add **Help…** to the README action table.

## 3. Verification

- [x] 3.1 Run `dotnet build -p:EnableWindowsTargeting=true` and `dotnet test`; both succeed with zero warnings and 198 passing tests.
- [x] 3.2 Review the window and content statically; the CI host is Linux and cannot launch the WPF window, so the manual `--mock` scroll, resize, and close check is left to a Windows run.

## Workflow follow-up

- Archive the change after review so the `user-guide` delta becomes the main spec.
