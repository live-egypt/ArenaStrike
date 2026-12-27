# Security Policy

## Supported Versions

The following versions of ArenaStrike are currently supported with security updates:

| Version | Supported          |
| ------- | ------------------ |
| Prototype / pre-release (current) | :construction: Reports handled per the disclosure policy below; no supported production release yet. |
| 1.0.x and later | :x: Not released yet. |

## Reporting a Vulnerability

We take the security and integrity of ArenaStrike very seriously. If you believe you have discovered a security vulnerability or vulnerability pattern in the server simulation, WebSocket protocol, client watchdog, or container infrastructure:

1. **Do not open a public issue.**
2. Send a detailed report privately through GitHub Security Advisory under the repository's **Security** -> **Advisories** tab by clicking **Report a vulnerability**.
3. Include the following details to help us investigate:
   - Type of vulnerability (e.g., Wire protocol deserialization flaw, input clamping bypass, speed-hack exploitation, DoS/resource exhaustion).
   - Step-by-step reproduction instructions or proof-of-concept payload.
   - Affected component (`ArenaStrike.Core`, `ArenaStrike.Server`, or `UnityClient`).
   - Potential impact on fair play or server availability.

## Disclosure Policy

- We will acknowledge receipt of your vulnerability report within 48 hours.
- We will provide a status update with an estimated remediation timeline within 7 days.
- Once fixed, security advisories will be published following standard coordinated disclosure procedures.
