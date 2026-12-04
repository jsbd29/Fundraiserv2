# Fundraiserv2

A crowdfunding web app where users create campaigns and anyone can donate. It is a rebuild of my 2023 bootcamp capstone, with the original security flaws fixed (SQL injection, plain-text passwords, forgeable cookies).

**Stack:** C# / .NET 10 (LTS) Minimal APIs · EF Core 10 · PostgreSQL · React + TypeScript (Vite) · GitHub Actions

## How I built this: AI-assisted engineering

I built Fundraiserv2 with an AI-assisted workflow, using Claude (Anthropic) as a coding agent alongside my own development.

- **I owned the product and the architecture.** I built the core features (authentication, campaign management, donations and the React UI). I also made the key technical decisions, such as .NET 10 LTS, JWT authentication and a single-project structure, and wrote down the trade-offs behind each one.
- **Claude co-authors and I review.** Claude drafts changes as small pull requests, one purpose each. I review, revise and approve every one before it is merged. Commits Claude helped write carry a `Co-Authored-By: Claude` trailer, so its contributions are visible.
- **AI-assisted code review.** I used Claude to audit the codebase for security, correctness and testing gaps, then turned the findings into a prioritized roadmap.
- **CI checks every change.** Every pull request must pass GitHub Actions: build, lint, type check and a scan for vulnerable packages. On its first run, CI caught a framework-version incompatibility and two vulnerable dependencies before they reached `main`.
- **The result:** faster delivery without lowering quality. I can explain every line of code in this repository.
