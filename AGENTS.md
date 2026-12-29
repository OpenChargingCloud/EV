# Working on EV

EV is the simulated electric vehicle: its battery, its charging sessions, its
commands and its web interface, in C# on .NET 11 with TypeScript and SCSS. It
is a library. The program that starts it is
[EVCLI](https://github.com/OpenChargingCloud/EVCLI). Use English for code,
comments, documentation and commit messages.

## Find the right file

[README.md](README.md) says what each file does, and why.

| Area | Where |
| --- | --- |
| The vehicle, its sessions, its link, its settings | `EV/EV.cs`, `EV.Session.cs`, `EV.Link.cs`, `EV.Configuration.cs` |
| The wire, one session, the credentials | `EV/ISO15118/` |
| The sections of the configuration file | `EV/Configuration/` |
| Commands at the prompt and over SSH | `EV/CommandLine/`, one file per command |
| The JSON API | `EV/HTTPAPI/EVHTTPAPI.cs` |
| Who may do what | `EV/VehicleAccess.cs` |
| The web interface | `EV/Frontend/` |
| Tests | `EVTests/`, and `*.test.ts` beside the pages |

Much of what a vehicle does is not here. Change it where it belongs:

- What every kind of node has - log, accounts, certificates, DNS, time, SSH,
  the shared pages imported as `@node/...` - is in
  [WWCP_Node](https://github.com/OpenChargingCloud/WWCP_Node).
- The protocol and its state machines are in
  [WWCP_ISO15118](https://github.com/OpenChargingCloud/WWCP_ISO15118).
- The command line switches are in EVCLI.

## Build and test

This repository does not build on its own. It references its siblings by
relative path, and EVCLI has all of them as submodules below `libs/`. Work in
a checkout of EVCLI, with the ISO schemas fetched as its `AGENTS.md` says.
From this directory:

```sh
dotnet build EVTests/EVTests.csproj
dotnet test EVTests/EVTests.csproj --no-build
```

- The build runs `npm ci` and webpack when the frontend changed.
  `-p:SkipFrontendBuild=true` leaves that out and reuses `EV/Frontend/dist`.
- The tests take minutes. Narrow a run with
  `--filter "FullyQualifiedName~VehicleCLITests"`.
- `VehicleConformance` runs the tests of WWCP_Node's test kit against a
  vehicle. When one of them fails, the cause may be in WWCP_Node.

The frontend, in `EV/Frontend`:

```sh
npm run typecheck
npm run typecheck:test
npm test
```

There is no CI here. The CI of EVCLI builds and tests this repository, at the
commit it pins.

## Rules to keep

- **The protocol is called ISO 15118**, never "V2G", in every text a person
  reads. Existing identifiers such as `V2GLink` and the configuration section
  `v2g` keep their names.
- **No "a" or "an" right before an interpolated name.** `SourceRulesTests`
  checks this.
- **ISO text and ISO schemas never enter the repository.**
- **A session writes into the log** as it runs, and
  `POST /api/v1/session` answers before the session is over.
- **A setting that is refused changes nothing.** 400 says what is wrong with
  it, 500 that the configuration file could not take it.
- **A new setting has several places**: its record in `EV/Configuration/`, the
  JSON API, the page, the README, and a test of each.
- **Never commit or print** what a running vehicle writes: accounts,
  certificates, SSH keys, logs and `configuration.json`.

## Packages

Update npm packages within the ranges of `package.json`, and commit
`package-lock.json` with it. TypeScript stays on 6. The `overrides` are there
against known vulnerabilities: remove one only when `npm audit` is clean
without it.

## Write tests

- Add a test that fails without the change, and see it fail.
- Take ports from `TestPorts` and `ClosedPort` of the test kit, never a fixed
  one.
- Wait for what the test checks, with a generous limit, and not for a fixed
  time. Machines under load are slow.

## Style

Follow the code around you: framework type names (`String`, `Boolean`),
parameters in PascalCase, locals in camelCase, aligned columns, `#region`
blocks named after their member, XML documentation. New files start with the
AGPL header of the existing ones. A comment says why, not what.

## Prepare the change

- Update [README.md](README.md) when it is affected.
- The subject of a commit says what is true now, the body says why.
- After a push, EVCLI still pins the old commit until it is advanced there.
- State which checks you ran and which you left out.
