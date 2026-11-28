# BetterMoonscraper

> **⚠️ NOTE: THIS IS NOT THE APPLICATION PROGRAM, THESE ARE THE SOURCE FILES. ⚠️**
>
> To download BetterMoonscraper, see this repository's [releases page](https://github.com/xethazyt-ai/Moonscraper-Chart-Editor-Online/releases).

## About
BetterMoonscraper is a chart editor for Clone Hero built on [Moonscraper Chart Editor](https://github.com/FireFox2000000/Moonscraper-Chart-Editor) by Alexander "FireFox" Ong. It adds Collab Mode (charting a song together live, with room codes), Clone Hero color profiles, highways and backgrounds, song video backgrounds, note flames, Pattern Blueprints and more.

It checks this repository's releases for updates and can install them itself (Help > Check for updates).

## Compiling from source 
Follow the instructions below for your desired platform to build and run from source.

### All Platforms
1. Download and install Unity 2018.4.23f1
2. Run Unity and open the project folder with it
3. Use the menu option Build Processes > Build Full Releases
  - Note that 7zip and Inno Setup are required to be installed to build distributables and installers respectively. 

### Runtime dependencies (Windows)
Required runtime dependencies are included with the build.

### Runtime dependencies (Linux)
The application requires the following dependencies to be installed:
- `ffmpeg sdl2 libx11-6 libgtk-3-0`
- `libbass` (included with the build)

A [`PKGBUILD` file for Arch Linux](aur/PKGBUILD) is included in the repository.

Other distribution packagers can use the `PKGBUILD` file for reference.

## Windows says "Windows protected your PC"
Until the code signing certificate below builds up reputation, Windows may show a blue box the first time you open BetterMoonscraper. Click **More info**, then **Run anyway**.

## Code signing policy
Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).

- Committers and reviewers: Xethaz (XethazYT)
- Approvers: Xethaz (XethazYT)

Windows builds are made by GitHub Actions on GitHub-hosted runners, straight from this repository's source.

**Privacy policy:** BetterMoonscraper doesn't collect or send any personal data. It only connects to other computers when you start or join a Collab Mode session, when it checks GitHub for updates (turn this off in Help > Updates), or when you press Fill from name+artist (an iTunes search). Collab Mode room codes go through Epic Online Services, which only sees an anonymous device ID. People in your session see the Collab name and color you pick.

## License
BetterMoonscraper is free and open source under the BSD 3-Clause License, the same license as Moonscraper Chart Editor. Moonscraper's original copyright notice is kept in [LICENSE](LICENSE), alongside BetterMoonscraper's. Every download includes `LICENSE.txt` and `THIRD-PARTY-NOTICES.txt`. BetterMoonscraper is not made or endorsed by Alexander Ong, Clone Hero, or Epic Games, and contains no Clone Hero art.

- See [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt) for the libraries BetterMoonscraper adds or ships (BASS, Epic Online Services, encoders, fonts).
- See [SIGNING.md](SIGNING.md) for how the Windows build gets code signed.

Moonscraper's original license notes:
- See [attribution.txt](https://github.com/FireFox2000000/Moonscraper-Chart-Editor/blob/master/Moonscraper%20Chart%20Editor/Assets/Documentation/attribution.txt) for third party libraries and resources included in this repository.
- See [LICENSE](LICENSE).
- The BASS audio library (a dependency of this application) is a commercial product. While it is free for non-commercial use, please ensure to obtain a valid licence if you plan on distributing any application using it commercially.
- The "Moonscraper" and "Moonscraper Chart Editor" branding and namesake are not covered by the licensing. Copyright to the application and it's branding is automatically granted to only Alexander "FireFox" Ong as per Australian copyright law. Although the source is free to use within the guidance of the linked license, do not use the Moonscraper Chart Editor namesake or branding imagery (such as the logo), attempt to act as the copyright holder, or violate copyright in any way without obtaining explicit permission from myself. 
