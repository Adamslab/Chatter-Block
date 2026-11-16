# Forking and local development

The fork is [Adamslab/Chatter-Block](https://github.com/Adamslab/Chatter-Block).
Its original parent is FreneticLLC/KeyboardChatterBlocker. The local development
checkout is the `Chatter-Block` folder beside the earlier archive-based project.
The released edition is on `master`. Use a new development branch for future
changes and merge it after checking the tests and build reports.

For an existing clone, use the day-to-day instructions below. The setup steps
are also useful when preparing another clean checkout from a source archive.

## Create and clone the fork

The Adamslab fork already exists. If setting up a different fork, create it from
the [original project](https://github.com/FreneticLLC/KeyboardChatterBlocker/fork)
first. A local release build does not create a hosted repository.

From the prepared source folder, clone the fork into a new folder beside it:

```powershell
git clone https://github.com/Adamslab/Chatter-Block.git ../Chatter-Block
git -C ../Chatter-Block remote add upstream https://github.com/FreneticLLC/KeyboardChatterBlocker.git
git -C ../Chatter-Block fetch upstream --tags
git -C ../Chatter-Block switch -c development/chatter-block
pwsh -NoProfile -File ./tools/Apply-ForkSource.ps1 -CheckoutPath ../Chatter-Block
```

The helper checks that the clone is clean and shares history with the fetched
`upstream/master`. It removes obsolete tracked files, copies the current source,
and stages the changes for review. It leaves `.git` and the commit history alone
and does not commit or push. It refuses dirty or overlapping folders and links
that could send a file operation outside the checkout.

The helper was tested with a local sample repository: it kept history, staged
the expected files, removed an obsolete tracked file, and refused a dirty retry.
That test did not create a GitHub fork or test GitHub authentication.

## Review and commit

Move into the new clone, review the staged changes, and run the release checks:

```powershell
Set-Location ../Chatter-Block
git diff --cached --check
git diff --cached --stat
pwsh -NoProfile -File ./tools/New-Release.ps1
git commit -m "Introduce Chatter Block edition and verified portable release"
git push --set-upstream origin development/chatter-block
```

Use your own Git author identity and GitHub credentials. Open a pull request
inside your fork to merge the branch into its default branch. Once reviewed,
tag the merged commit and attach the prepared files to a GitHub Release.
The source ZIP does not include `.git`, so keep developing in the clone.

## Day-to-day work

Open `ChatterBlock.sln` in the clone and use a new branch for each change. Run
`tools/Build.ps1 -Test` before committing. For a release, run
`tools/New-Release.ps1` and review its reports before tagging and publishing.

The `.gitignore` excludes build output, release files, private settings, and old
logs. Fetch upstream updates and review them on a separate branch before merging
`upstream/master`. The code layout has changed considerably, so some merges may
need manual work. Replacing the folder with an upstream ZIP would lose local
changes and is not an update method.

See [GitHub's fork guide](https://docs.github.com/en/pull-requests/how-tos/work-with-forks/fork-a-repo)
and [the build guide](BUILDING.md) for more detail. Check hosted CI and publication
on GitHub; local checks do not confirm either one.
