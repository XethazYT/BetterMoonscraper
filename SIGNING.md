# Code signing (getting rid of the blue Windows screen)

Windows shows "Windows protected your PC" (SmartScreen) for downloaded programs that aren't signed, or whose
signature hasn't built up reputation yet. A license file doesn't change that; a code signing certificate does.

The build workflow signs the app automatically once one of the options below is set up. Until then it builds
unsigned exactly as before, and the build log says "No code signing set up".

Even when signed, SmartScreen can still warn for the first downloads while Microsoft learns the signature. The
warning fades as more people download and run it, and it stays gone across new versions signed the same way.

## Option 1: SignPath Foundation (free for open-source projects)

1. Apply at https://signpath.org (Apply for free code signing). They check that the project is open source with an
   OSI license (BetterMoonscraper is BSD 3-Clause), is public, has releases, and is built by GitHub Actions.
   They may ask about the parts that aren't open source (Unity, BASS, Epic Online Services); answer that these are
   third-party runtime libraries and only BetterMoonscraper's own files are signed.
2. They also want a short code signing policy on the project page, for example in README.md:
   "Free code signing provided by SignPath.io, certificate by SignPath Foundation. Committers and reviewers:
   Xethaz (XethazYT). Approver: Xethaz (XethazYT). Privacy: this program only connects to other computers for Collab Mode
   sessions you start or join, to check GitHub for updates (can be turned off in Help > Updates), and to search iTunes
   when you press Fill from name+artist."
   Turn on two-factor sign-in on GitHub (they require it).
3. Once accepted, in SignPath: install the SignPath GitHub app on this repository, create a project with slug
   `BetterMoonscraper`, signing policies `test-signing` and `release-signing`, and an artifact configuration
   `initial` that signs `BetterMoonscraper.exe` (and `UnityPlayer.dll`) inside the uploaded folder. SignPath has a
   template for "zip file with PE files".
4. In GitHub, Settings > Secrets and variables > Actions, add secrets `SIGNPATH_API_TOKEN` (a CI user's API
   token) and `SIGNPATH_ORGANIZATION_ID`. If you named things differently, add repository variables
   `SIGNPATH_PROJECT_SLUG`, `SIGNPATH_TEST_POLICY`, `SIGNPATH_RELEASE_POLICY` or
   `SIGNPATH_ARTIFACT_CONFIGURATION`.

Builds from master use the release policy (you approve each signing in SignPath); other branches use the test
policy.

## Option 2: Azure Trusted Signing (about $10 a month)

1. Create an Azure account, then a Trusted Signing account (Basic plan) in the Azure portal.
2. Complete identity validation as an individual (needs a government ID; check that your country is supported).
3. Create a certificate profile (Public Trust).
4. Create an app registration, give it the "Trusted Signing Certificate Profile Signer" role on the account, and
   make a client secret.
5. Add GitHub secrets `AZURE_TENANT_ID`, `AZURE_CLIENT_ID`, `AZURE_CLIENT_SECRET`, `AZURE_SIGNING_ENDPOINT`
   (for example https://eus.codesigning.azure.net/), `AZURE_SIGNING_ACCOUNT` and `AZURE_SIGNING_PROFILE`.

If both are set up, SignPath is used.

## Checking it worked

The "Zip the app" step in the build log prints `Signature of BetterMoonscraper.exe: Valid` when signed
(`NotSigned` otherwise). On Windows, right-click the exe > Properties > Digital Signatures.
