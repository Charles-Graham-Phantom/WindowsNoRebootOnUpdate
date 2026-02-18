# Projects and dependencies analysis

This document provides a comprehensive overview of the projects and their dependencies in the context of upgrading to .NETCoreApp,Version=v10.0.

## Table of Contents

- [Executive Summary](#executive-Summary)
  - [Highlevel Metrics](#highlevel-metrics)
  - [Projects Compatibility](#projects-compatibility)
  - [Package Compatibility](#package-compatibility)
  - [API Compatibility](#api-compatibility)
- [Aggregate NuGet packages details](#aggregate-nuget-packages-details)
- [Top API Migration Challenges](#top-api-migration-challenges)
  - [Technologies and Features](#technologies-and-features)
  - [Most Frequent API Issues](#most-frequent-api-issues)
- [Projects Relationship Graph](#projects-relationship-graph)
- [Project Details](#project-details)

  - [NoRebootPackager\NoRebootPackager.wapproj](#norebootpackagernorebootpackagerwapproj)
  - [NoRebootWorker\NoRebootWorker.csproj](#norebootworkernorebootworkercsproj)
  - [WindowsNoRebootOnUpdate\WindowsNoRebootOnUpdate.csproj](#windowsnorebootonupdatewindowsnorebootonupdatecsproj)


## Executive Summary

### Highlevel Metrics

| Metric | Count | Status |
| :--- | :---: | :--- |
| Total Projects | 3 | 2 require upgrade |
| Total NuGet Packages | 4 | All compatible |
| Total Code Files | 8 |  |
| Total Code Files with Incidents | 5 |  |
| Total Lines of Code | 521 |  |
| Total Number of Issues | 9 |  |
| Estimated LOC to modify | 7+ | at least 1.3% of codebase |

### Projects Compatibility

| Project | Target Framework | Difficulty | Package Issues | API Issues | Est. LOC Impact | Description |
| :--- | :---: | :---: | :---: | :---: | :---: | :--- |
| [NoRebootPackager\NoRebootPackager.wapproj](#norebootpackagernorebootpackagerwapproj) | net451 | 🟢 Low | 0 | 0 |  | WinUI, Sdk Style = True |
| [NoRebootWorker\NoRebootWorker.csproj](#norebootworkernorebootworkercsproj) | net10.0 | ✅ None | 0 | 0 |  | DotNetCoreApp, Sdk Style = True |
| [WindowsNoRebootOnUpdate\WindowsNoRebootOnUpdate.csproj](#windowsnorebootonupdatewindowsnorebootonupdatecsproj) | net8.0-windows10.0.19041.0 | 🟢 Low | 0 | 7 | 7+ | WinForms, Sdk Style = True |

### Package Compatibility

| Status | Count | Percentage |
| :--- | :---: | :---: |
| ✅ Compatible | 4 | 100.0% |
| ⚠️ Incompatible | 0 | 0.0% |
| 🔄 Upgrade Recommended | 0 | 0.0% |
| ***Total NuGet Packages*** | ***4*** | ***100%*** |

### API Compatibility

| Category | Count | Impact |
| :--- | :---: | :--- |
| 🔴 Binary Incompatible | 0 | High - Require code changes |
| 🟡 Source Incompatible | 3 | Medium - Needs re-compilation and potential conflicting API error fixing |
| 🔵 Behavioral change | 4 | Low - Behavioral changes that may require testing at runtime |
| ✅ Compatible | 1283 |  |
| ***Total APIs Analyzed*** | ***1290*** |  |

## Aggregate NuGet packages details

| Package | Current Version | Suggested Version | Projects | Description |
| :--- | :---: | :---: | :--- | :--- |
| Microsoft.Extensions.Hosting | 10.0.3 |  | [NoRebootWorker.csproj](#norebootworkernorebootworkercsproj) | ✅Compatible |
| Microsoft.Extensions.Hosting.WindowsServices | 10.0.3 |  | [NoRebootWorker.csproj](#norebootworkernorebootworkercsproj) | ✅Compatible |
| Microsoft.Windows.SDK.BuildTools | 10.0.26100.7705 |  | [NoRebootPackager.wapproj](#norebootpackagernorebootpackagerwapproj)<br/>[WindowsNoRebootOnUpdate.csproj](#windowsnorebootonupdatewindowsnorebootonupdatecsproj) | ✅Compatible |
| Microsoft.WindowsAppSDK | 1.8.260209005 |  | [WindowsNoRebootOnUpdate.csproj](#windowsnorebootonupdatewindowsnorebootonupdatecsproj) | ✅Compatible |

## Top API Migration Challenges

### Technologies and Features

| Technology | Issues | Percentage | Migration Path |
| :--- | :---: | :---: | :--- |

### Most Frequent API Issues

| API | Count | Percentage | Category |
| :--- | :---: | :---: | :--- |
| T:Windows.UI.Color | 3 | 42.9% | Source Incompatible |
| T:System.Uri | 2 | 28.6% | Behavioral Change |
| M:System.Uri.#ctor(System.String) | 2 | 28.6% | Behavioral Change |

## Projects Relationship Graph

Legend:
📦 SDK-style project
⚙️ Classic project

```mermaid
flowchart LR
    P1["<b>📦&nbsp;NoRebootPackager.wapproj</b><br/><small>net451</small>"]
    P2["<b>📦&nbsp;NoRebootWorker.csproj</b><br/><small>net10.0</small>"]
    P3["<b>📦&nbsp;WindowsNoRebootOnUpdate.csproj</b><br/><small>net8.0-windows10.0.19041.0</small>"]
    P1 --> P2
    P1 --> P3
    click P1 "#norebootpackagernorebootpackagerwapproj"
    click P2 "#norebootworkernorebootworkercsproj"
    click P3 "#windowsnorebootonupdatewindowsnorebootonupdatecsproj"

```

## Project Details

<a id="norebootpackagernorebootpackagerwapproj"></a>
### NoRebootPackager\NoRebootPackager.wapproj

#### Project Info

- **Current Target Framework:** net451
- **Proposed Target Framework:** net10.0-windows10.0.26100.0
- **SDK-style**: True
- **Project Kind:** WinUI
- **Dependencies**: 2
- **Dependants**: 0
- **Number of Files**: 56
- **Number of Files with Incidents**: 1
- **Lines of Code**: 0
- **Estimated LOC to modify**: 0+ (at least 0.0% of the project)

#### Dependency Graph

Legend:
📦 SDK-style project
⚙️ Classic project

```mermaid
flowchart TB
    subgraph current["NoRebootPackager.wapproj"]
        MAIN["<b>📦&nbsp;NoRebootPackager.wapproj</b><br/><small>net451</small>"]
        click MAIN "#norebootpackagernorebootpackagerwapproj"
    end
    subgraph downstream["Dependencies (2"]
        P2["<b>📦&nbsp;NoRebootWorker.csproj</b><br/><small>net10.0</small>"]
        P3["<b>📦&nbsp;WindowsNoRebootOnUpdate.csproj</b><br/><small>net8.0-windows10.0.19041.0</small>"]
        click P2 "#norebootworkernorebootworkercsproj"
        click P3 "#windowsnorebootonupdatewindowsnorebootonupdatecsproj"
    end
    MAIN --> P2
    MAIN --> P3

```

### API Compatibility

| Category | Count | Impact |
| :--- | :---: | :--- |
| 🔴 Binary Incompatible | 0 | High - Require code changes |
| 🟡 Source Incompatible | 0 | Medium - Needs re-compilation and potential conflicting API error fixing |
| 🔵 Behavioral change | 0 | Low - Behavioral changes that may require testing at runtime |
| ✅ Compatible | 0 |  |
| ***Total APIs Analyzed*** | ***0*** |  |

<a id="norebootworkernorebootworkercsproj"></a>
### NoRebootWorker\NoRebootWorker.csproj

#### Project Info

- **Current Target Framework:** net10.0✅
- **SDK-style**: True
- **Project Kind:** DotNetCoreApp
- **Dependencies**: 0
- **Dependants**: 1
- **Number of Files**: 4
- **Lines of Code**: 49
- **Estimated LOC to modify**: 0+ (at least 0.0% of the project)

#### Dependency Graph

Legend:
📦 SDK-style project
⚙️ Classic project

```mermaid
flowchart TB
    subgraph upstream["Dependants (1)"]
        P1["<b>📦&nbsp;NoRebootPackager.wapproj</b><br/><small>net451</small>"]
        click P1 "#norebootpackagernorebootpackagerwapproj"
    end
    subgraph current["NoRebootWorker.csproj"]
        MAIN["<b>📦&nbsp;NoRebootWorker.csproj</b><br/><small>net10.0</small>"]
        click MAIN "#norebootworkernorebootworkercsproj"
    end
    P1 --> MAIN

```

### API Compatibility

| Category | Count | Impact |
| :--- | :---: | :--- |
| 🔴 Binary Incompatible | 0 | High - Require code changes |
| 🟡 Source Incompatible | 0 | Medium - Needs re-compilation and potential conflicting API error fixing |
| 🔵 Behavioral change | 0 | Low - Behavioral changes that may require testing at runtime |
| ✅ Compatible | 0 |  |
| ***Total APIs Analyzed*** | ***0*** |  |

<a id="windowsnorebootonupdatewindowsnorebootonupdatecsproj"></a>
### WindowsNoRebootOnUpdate\WindowsNoRebootOnUpdate.csproj

#### Project Info

- **Current Target Framework:** net8.0-windows10.0.19041.0
- **Proposed Target Framework:** net10.0-windows10.0.22000.0
- **SDK-style**: True
- **Project Kind:** WinForms
- **Dependencies**: 0
- **Dependants**: 1
- **Number of Files**: 67
- **Number of Files with Incidents**: 4
- **Lines of Code**: 472
- **Estimated LOC to modify**: 7+ (at least 1.5% of the project)

#### Dependency Graph

Legend:
📦 SDK-style project
⚙️ Classic project

```mermaid
flowchart TB
    subgraph upstream["Dependants (1)"]
        P1["<b>📦&nbsp;NoRebootPackager.wapproj</b><br/><small>net451</small>"]
        click P1 "#norebootpackagernorebootpackagerwapproj"
    end
    subgraph current["WindowsNoRebootOnUpdate.csproj"]
        MAIN["<b>📦&nbsp;WindowsNoRebootOnUpdate.csproj</b><br/><small>net8.0-windows10.0.19041.0</small>"]
        click MAIN "#windowsnorebootonupdatewindowsnorebootonupdatecsproj"
    end
    P1 --> MAIN

```

### API Compatibility

| Category | Count | Impact |
| :--- | :---: | :--- |
| 🔴 Binary Incompatible | 0 | High - Require code changes |
| 🟡 Source Incompatible | 3 | Medium - Needs re-compilation and potential conflicting API error fixing |
| 🔵 Behavioral change | 4 | Low - Behavioral changes that may require testing at runtime |
| ✅ Compatible | 1283 |  |
| ***Total APIs Analyzed*** | ***1290*** |  |

