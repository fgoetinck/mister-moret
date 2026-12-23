# Contributing to MisterMoret

![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)
![.NET 8.0](https://img.shields.io/badge/.NET-8.0-512bd4.svg?logo=dotnet)
![.NET 9.0](https://img.shields.io/badge/.NET-9.0-512bd4.svg?logo=dotnet)
![.NET 10.0](https://img.shields.io/badge/.NET-10.0-512bd4.svg?logo=dotnet)
[![NuGet](https://img.shields.io/badge/NuGet-fgoetinck-blue.svg?logo=nuget)](https://www.nuget.org/profiles/fgoetinck)
[![GitHub](https://img.shields.io/badge/GitHub-fgoetinck-181717.svg?logo=github)](https://github.com/fgoetinck)

First off, thank you for considering contributing to **MisterMoret**! It's people like you that make this project such a great tool for the .NET community.

## 📖 Table of Contents

- [📜 Code of Conduct](#-code-of-conduct)
- [✨ How Can I Contribute?](#-how-can-i-contribute)
  - [🐛 Reporting Bugs](#-reporting-bugs)
  - [💡 Suggesting Enhancements](#-suggesting-enhancements)
- [🛠️ Pull Requests](#️-pull-requests)
- [📦 Releasing](#-releasing)
- [🚀 Development Setup](#-development-setup)
- [⚖️ License](#️-license)
- [👤 Author](#-author)

---

## 📜 Code of Conduct

By participating in this project, you are expected to uphold standard professional behavior and treat all contributors with respect.

> [!TIP]
> Friendly and constructive communication is the key to a healthy open-source environment.

## ✨ How Can I Contribute?

### 🐛 Reporting Bugs

* Check the [issue tracker](https://github.com/fgoetinck/MisterMoret/issues) to see if the bug has already been reported.
* If not, create a new issue using the **Bug Report** template.
* Include as much detail as possible:
    * Steps to reproduce the issue.
    * Expected behavior vs. actual behavior.
    * Screenshots or code snippets if applicable.

### 💡 Suggesting Enhancements

* Check the [issue tracker](https://github.com/fgoetinck/MisterMoret/issues) to see if the enhancement has already been suggested.
* If not, create a new issue using the **Feature Request** template.

## 🛠️ Pull Requests

1. **Fork** the repository.
2. **Create a new branch** for your feature, bug fix, or hotfix:
   ```bash
   git checkout -b feature/your-feature-name
   # or
   git checkout -b fix/your-fix-name
   # or (for critical fixes that go directly to main)
   git checkout -b hotfix/your-fix-name
   ```
3. **Make your changes** following the existing code style.
4. **Commit your changes**:
   ```bash
   git commit -m 'Add some feature'
   ```
5. **Push to the branch**:
   ```bash
   git push origin feature/your-feature-name
   ```
6. **Open a Pull Request**:
   - `feature/*` and `fix/*` branches → open against `dev`.
   - `hotfix/*` branches → open against `main`. These trigger an immediate NuGet publish and require a version bump. After merging, backmerge `main` into `dev`.

## 📦 Releasing

Releases are done by the maintainer. Each package has its own version.

1. Create `release/<package>-<version>` from `dev`, for example `release/http-1.0.0-beta.16`.
2. For every package that changed, set the new version in three places in `src/MisterMoret.<Package>/`:
   - `<Version>` in the `.csproj`;
   - `CHANGELOG.md`: move the entries under `[Unreleased]` to `## [<version>] - <yyyy-mm-dd>`;
   - `README.md`: the `dotnet add package` command.
3. When Results changed and Http or Try needs the new version, release that package too.
4. Open a pull request against `main` and merge it with **Create a merge commit**. The publish workflow looks for `/release/` or `/hotfix/` in the merge commit message, so a squash merge publishes nothing.
5. Approve the `nuget` environment. The packages go to NuGet.org, and the website is rebuilt with the new versions.
6. Merge `main` back into `dev` with a pull request, also with a merge commit.

## 🚀 Development Setup

To get started with development, you'll need:

* **.NET 8.0 SDK** or later.
* Your favorite IDE: **Visual Studio**, **JetBrains Rider**, or **VS Code**.

> [!NOTE]
> Ensure all tests pass before submitting your Pull Request.

## ⚖️ License

By contributing, you agree that your contributions will be licensed under the [MIT License](LICENSE).

## 👤 Author

**Frédéric Goetinck-Moret**
- [NuGet Profile](https://www.nuget.org/profiles/fgoetinck)
- [GitHub Profile](https://github.com/fgoetinck)
