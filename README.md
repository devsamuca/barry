# Barry

A small command-line toolbox for everyday Windows chores: managing files, checking the machine, finding what is holding a port, killing processes, and powering the PC off.

```
> barry port 5000
Port 5000 is used by:
  node (PID 1234)  TCP 0.0.0.0:5000  LISTENING
Run 'barry kill 1234' to stop it.
```

## Installation

On Windows 10 or 11, run this in PowerShell:

```powershell
irm https://raw.githubusercontent.com/devsamuca/barry/main/install.ps1 | iex
```

It downloads the latest release to `%LOCALAPPDATA%\Programs\barry` and adds that folder to your user `PATH`. .NET does not need to be installed. Open a new terminal and run `barry help`.

Run the same command again to update. To uninstall, delete that folder and remove it from your `PATH`.

## Building from source

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```
dotnet publish Barry.Cli -c Release -o C:\tools\barry
```

The file commands (`create`, `delete`, `list`, `size`, `tree`), `uuid` and `template` also work on Linux and macOS. The system commands are Windows-only.

To run it without installing:

```
dotnet run --project Barry.Cli -- <command> [options]
```

## Commands

| Command | Alias | What it does |
|---|---|---|
| [`create`](#create) | `new` | Create one or more files |
| [`delete`](#delete) | `rm` | Delete one or more files |
| [`list`](#list) | `ls` | List the files in a directory |
| [`size`](#size) | `du` | Show the size of files and directories |
| [`tree`](#tree) | | Show a directory as a tree |
| [`clean-temp`](#clean-temp) | | Empty the Windows temp folders |
| [`info`](#info) | | Show OS, CPU, RAM, disks and uptime |
| [`ip`](#ip) | | Show the local and public IP |
| [`wifi`](#wifi) | | Show the current Wi-Fi network and its password |
| [`port`](#port) | | Show which process is using a port |
| [`kill`](#kill) | | End a process by name or PID |
| [`restart`](#restart-and-shutdown) | `reboot` | Restart the computer |
| [`shutdown`](#restart-and-shutdown) | `poweroff` | Shut down the computer |
| [`suspend`](#suspend) | `sleep` | Put the computer to sleep |
| [`uuid`](#uuid) | `guid` | Generate random UUIDs |
| [`template`](#template) | | Run a saved sequence of commands |
| `help` | | Show help for Barry or for a command |

Run `barry help <command>` (or `barry <command> --help`) for the full list of options.

### create

```
barry create <paths>... [-c|--content <content>] [-f|--force]
```

Creates the files and any missing directories. An existing file is never overwritten unless you pass `--force`.

```
barry create notes.txt src/app/config.json
barry create hello.txt -c "hello world"
```

### delete

```
barry delete <paths>... [-f|--force]
```

Deletes files permanently (they do not go to the Recycle Bin). Directories are never deleted. A missing file is an error unless you pass `--force`. The other files in the list are still deleted.

### list

```
barry list [directory] [-r|--recursive] [-p|--pattern <pattern>] [-a|--sizes]
```

Lists the files in a directory (the current one by default), sorted by name and colored by type. With `-r`, files in subdirectories are grouped under each subdirectory. With `-a`, each file shows its size and each subdirectory the total of the matching files inside it; without `-r`, the subdirectories are listed too, each with its total size (with `-p`, only the ones that have matching files). The summary ends with the overall total.

```
> barry list src -r -p "*.cs" -a
E:\dev\barry\src
  1.2 KB  Program.cs

  6.4 KB  Commands\
  3.1 KB    CreateCommand.cs
  3.3 KB    DeleteCommand.cs

3 file(s), 7.6 KB

> barry list -a
E:\dev\barry
   1.1 KB  .gitignore
   5.2 KB  README.md
   2.4 MB  Barry.Cli\
  12.1 MB  Barry.Cli.Tests\

2 file(s), 2 folder(s), 14.5 MB
```

### size

```
barry size [paths]... [-b|--bytes]
```

Shows the total size of files and directories, including subdirectories and hidden files. Links are not followed, so nothing is counted twice. Several paths get a total at the end.

```
> barry size Barry.Cli Barry.Cli.Tests
 1.9 MB  E:\dev\barry\Barry.Cli (117 file(s), 44 folder(s))
11.9 MB  E:\dev\barry\Barry.Cli.Tests (272 file(s), 44 folder(s))
13.8 MB  Total
```

### tree

```
barry tree [directory] [-d|--depth <depth>] [-a|--all]
```

Shows the folders and files of a directory (the current one by default) as a tree, folders first, sorted by name.

- `--depth`: how many levels to show. `1` shows only the directory's own entries. Unlimited by default.
- `bin`, `obj`, `node_modules` and `.git` are left out unless you pass `--all`.
- Links are shown but not followed.

```
> barry tree src -d 2
E:\dev\app\src
├── app\
│   └── main.cs
└── util.cs

1 folder(s), 2 file(s)
```

### clean-temp

```
barry clean-temp [-n|--dry-run]
```

Deletes the contents of `%TEMP%` and `%SystemRoot%\Temp`, keeping the folders themselves.

- Files in use or without permission are skipped and counted in the summary.
- Links inside the temp folders are removed without touching what they point to.
- Run it as administrator to also clean what is locked in `C:\Windows\Temp`.
- Use `--dry-run` first to see how much would be deleted.

### info

```
> barry info
OS:      Windows 11 Pro 25H2 (build 26300), X64
Machine: MY-PC
CPU:     AMD Ryzen 5 3600 6-Core Processor (12 logical processors)
RAM:     12.8 GB used of 16 GB (80%)
Disk C:  403.4 GB used of 476 GB (85%), 72.6 GB free
Uptime:  1d 22h 56m
```

### ip

```
barry ip [-l|--local]
```

Shows the IPv4 address of each active network adapter and the public IP. The public IP is looked up at [api.ipify.org](https://api.ipify.org). Use `--local` to skip that request.

### wifi

```
barry wifi [-p|--password]
```

Shows the Wi-Fi network you are connected to: name, signal, security and adapter.

```
> barry wifi --password
Network:  Home
Signal:   82%
Security: WPA2-Personal
Adapter:  Wi-Fi
Password: hunter2
```

- `--password`: also shows the password Windows saved for the network. Open and enterprise networks have none.
- If Windows only returns the password encrypted, run it as administrator.

### port

```
barry port <port>
```

Shows which processes are listening on or connected through a local port, based on `netstat -ano`.

### kill

```
barry kill <name|pid> [-y|--yes] [-t|--tree]
```

Finds the processes by name (`node` or `node.exe`) or PID, lists them and asks for confirmation before ending them. Anything other than `y` or `yes` cancels.

- `--yes`: skip the confirmation.
- `--tree`: also end the child processes.
- Barry never kills itself.

### restart and shutdown

```
barry restart  [-t|--delay <seconds>] [--now] [-f|--force] [-c|--cancel]
barry shutdown [-t|--delay <seconds>] [--now] [-f|--force] [-c|--cancel]
```

By default the computer restarts or shuts down after **30 seconds**, while Windows shows a warning.

- `--now`: no delay.
- `--force`: closes running apps without waiting for them. **Unsaved work is lost.**
- `--cancel`: cancels any pending restart or shutdown.

```
barry shutdown -t 3600
barry shutdown --cancel
```

### suspend

```
barry suspend
```

Puts the computer to sleep (not hibernation).

### uuid

```
barry uuid [-n|--count <count>] [-u|--upper]
```

Generates random UUIDs (version 4), one per line. `--count` goes up to 10000.

```
> barry uuid -n 2
0f8fad5b-d9cb-469f-a165-70867728950e
7c9e6679-7425-40de-944b-e07fc1f90ae7
```

### template

```
barry template <name> [<values>...] [-n|--dry-run] [-k|--continue-on-error]
barry template add <name> [-s|--step <command>]... [-p|--param <name>]... [-d|--description <text>]
barry template list
barry template show <name>
barry template edit <name>
barry template remove <name>
```

Saves a sequence of commands under a name and runs it later. Every step runs in the current directory, one after the other, and Barry stops at the first step that fails unless you pass `--continue-on-error`. `--dry-run` only prints the commands.

```
barry template add typescript-project -p name -d "Node + TypeScript" -s "npm init -y" -s "npm i -D typescript @types/node" -s "npx tsc --init"
barry template typescript-project my-app
```

Without `--step`, `add` creates an empty template and opens it in your editor (`$VISUAL`, `$EDITOR`, or Notepad). Templates are JSON files in `%APPDATA%\barry\templates` (`~/.config/barry/templates` on Linux and macOS), so you can also copy them between machines:

```json
{
  "description": "Node + TypeScript",
  "shell": "pwsh",
  "parameters": ["name"],
  "steps": [
    "npm init -y",
    "npm pkg set name={name}",
    "npm i -D typescript @types/node",
    "npx tsc --init"
  ]
}
```

- `parameters` are filled in order from the values after the name and used as `{name}` in the steps.
- `shell` is optional: `pwsh`, `powershell`, `cmd`, `bash`, `sh` or any shell that takes `-c`. By default Barry uses `pwsh` if it is installed, otherwise `powershell` (`sh` on Linux and macOS).
- Each step is a separate process, so a `cd` in one step does not carry over to the next.

## Exit codes

| Code | Meaning |
|---|---|
| `0` | Success |
| `1` | Something failed or was cancelled (the message says what) |

## Development

```
dotnet build
dotnet test
```

The project is split into:

```
Barry.Cli/
├── Commands/   command definitions (options, validation, output)
├── Services/   the actual work (files, processes, network, power)
├── Models/     result records
└── Enums/      status enums
Barry.Cli.Tests/
├── Commands/   end-to-end tests of each command
├── Services/   tests of the services
├── Fakes/      stand-ins for processes and system calls
└── Helpers/    CliRunner and TempDirectory
```

### Releasing

Push a version tag:

```
git tag v1.0.0
git push origin v1.0.0
```

The [release workflow](.github/workflows/release.yml) runs the tests, builds a self-contained `barry.exe`, and attaches `barry-win-x64.zip` to a GitHub release. `install.ps1` always downloads the latest release.

The tests never touch the real system: they use temporary folders, and fakes replace `shutdown.exe`, `netstat`, process killing, sleep, Wi-Fi and the public IP lookup.

### Conventions

- One class, record or enum per file.
- No interfaces. Dependencies that tests need to replace are passed as delegates (`Func<...>`).
- No comments, including XML doc comments.
- All user-facing text is in English.
