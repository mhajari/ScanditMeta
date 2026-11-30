# Git workflow: from idea to merged code

Every change in this repo follows the same path. That way the history explains itself and `main` always works.

## 1. Issue: describe the problem before the code
- **Title**: what the user gets, not how. Example: *"Start recording hands-free by saying "Hey Scandit""*.
- **Description**: Problem, What to build, Done when (a checklist you can test).
- Labels (`voice`, `unity`, `quest3`, `scandit`, `enhancement`, `docs`), and link it to the roadmap issue as a **sub-issue**.

## 2. Roadmap: one issue that lists the milestones
The roadmap issue (#1) holds a checklist of milestones. Each milestone gets its own issue when work starts, and is ticked when its pull request merges.

## 3. Branch: one branch per issue
```
git checkout main
git pull
git checkout -b feature/wake-word-recording
```
Name it `feature/...`, `fix/...` or `docs/...`, plus a short description.

## 4. Commits: small, with clear messages
```
git add ScanditMeta/
git commit -m "Add wake word session state machine with tests"
```
First line: imperative, under about 70 characters ("Add ...", "Fix ...").

## 5. Push
```
git push -u origin feature/wake-word-recording
```

## 6. Pull request
- **Title**: like a good commit title.
- **Description**: *What* changed, *Why*, *How to test*, and `Closes #3` so the issue closes automatically when it merges.
- CI (GitHub Actions) builds and tests it. Only merge when it's green.

## 7. Merge and clean up
- Merge on GitHub (**Squash and merge** keeps `main` to one commit per feature).
- **Delete the branch** (button on the PR page). Locally:
  ```
  git checkout main
  git pull
  git branch -d feature/wake-word-recording
  ```
- Tick the milestone in the roadmap issue.

## 8. Documentation goes in the same pull request
If a change affects how to run or understand the app, update `README.md` or `docs/` in the same PR. Docs that lag behind the code are worse than none.

## 9. Unity specifics
- Commit the `.meta` file next to every asset and script. Unity uses it to link references; a missing `.meta` breaks scenes and prefabs.
- Never commit `Library/`, `Temp/`, `Logs/`, `UserSettings/` or builds (the `.gitignore` handles it).
- Never commit keys: they go in `Resources/ScanditMetaSecrets/`, which is ignored.
- Anything that needs the headset to verify goes in the PR's *How to test* as a checklist for the person with the Quest 3.
