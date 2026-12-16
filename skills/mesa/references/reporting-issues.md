# Reporting outdated guidance

Two cases. An official source has confirmed that something in MESA is wrong or stale: that goes to
MESA's repository, https://github.com/EthanC/MESA. Or the official documentation itself disagrees
with the installed engine: that goes to the documentation's repository
([below](#when-the-official-documentation-is-wrong)).

In both, the report is the user's to make. Ask first, and open nothing without a yes.

## When MESA is wrong

1. **Follow the official source** and carry on with the task. The report never blocks the work.
2. **Tell the user** what MESA said, what is actually true, and how you know.
3. **Ask the user** whether you may open an issue at https://github.com/EthanC/MESA/issues, so that
   the next person does not hit the same thing. Open one only after a yes.
4. **Search first.** Look through the repository's open and closed issues for the same claim, and
   add to an existing issue instead of opening a second one.

## What the issue contains

Keep it to one screen. The repository has a form for this ("Outdated guidance"), with these fields:

- **Where**: the MESA file and heading, and the sentence or snippet that is wrong, quoted.
- **Source**: what the official source says. Give the URL and the date you fetched it, or the exact
  command and its output. Add the engine version (`<engine>/.version`, or `editor_status`).
- **Evidence**: the smallest thing that settles it, such as one compiler error or one console line.
- **Suggested wording**: a sentence or two. The maintainers write the fix.
- **Last line**: MESA's attribution line, which [SKILL.md](../SKILL.md#attribution) gives.

## Rules

- **One problem per issue.** Three findings from one session are three issues.
- **Evidence before analysis.** Lead with what you ran and what came back.
- **Short.** Describe the problem. Leave rewritten files and long proposals out.
- **Private details stay out**: user names in paths, project names, game files, anything from the
  user's other work.

After a yes, open the issue with whatever GitHub access you have, titled `<file>: <what is wrong>`.
If the user would rather do it themselves, give them the title and body to paste, and point them
to GitHub's guide:
https://docs.github.com/en/issues/tracking-your-work-with-issues/using-issues/creating-an-issue

## When the official documentation is wrong

When a documentation page shows something the installed engine rejects, such as a call that does
not compile, tell the user and ask whether they want it reported. The pages live in
https://github.com/Facepunch/sbox-docs, as markdown under `docs/`, and its README welcomes pull
requests. Offer the choices:

1. an issue that describes the mismatch;
2. a pull request that corrects the page;
3. both; or
4. neither.

The same rules apply: one problem, evidence first (the page's URL, the date fetched, the engine
version and the compiler's message), short, nothing private, and the same attribution line last.
Check that the engine build is not simply older or newer than the page: say which branch of s&box is
installed.

## What is not a MESA issue

- **A bug in s&box or in an official mount.** Those belong to
  https://github.com/Facepunch/sbox-public and https://github.com/Facepunch/sbox-mounts. Tell the
  user, and ask before reporting there too.
- **A game's file format.** MESA does not cover formats.
