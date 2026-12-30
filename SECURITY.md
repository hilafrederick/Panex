# Security Policy

Panex is an **offline Windows desktop scientific application** distributed as a public beta (`1.0.0-beta.1`). It stores user preferences (`%LOCALAPPDATA%\Panex\theme.txt`) and custom materials (`%LOCALAPPDATA%\Panex\Data\Material_User.json`) locally, with no account system or cloud service.

## Supported Versions

| Version | Support |
| --- | --- |
| `1.0.0-beta.1` | Security fixes on a best-effort basis |
| `1.0.0` (earlier release) | Upgrade to `1.0.0-beta.1` recommended |

## Report a Vulnerability Privately

Do **not** open a public issue for unsafe file parsing, installer tampering, or other security vulnerabilities.

Use [GitHub Private Vulnerability Reporting](https://github.com/hilafrederick/Panex/security/advisories/new) if enabled, or email `fchila@pnri.dost.gov.ph` with subject `[Panex Security] <short summary>`.

Include the Panex version, steps to reproduce (or a minimal proof-of-concept file), and expected versus observed behavior. Remove sensitive or private details before sending.

## Verify Downloads

Download installers only from the [official GitHub Releases page](https://github.com/hilafrederick/Panex/releases) and compare their SHA-256 hash against the published `SHA256SUMS.txt` file before running. See [verification instructions](RELEASE_NOTES.md#verify-downloads).

Beta Windows installers are unsigned (not Authenticode code-signed); Windows SmartScreen may display an “unknown publisher” warning.
