## Development Contributions

Sharp Shooter began as a project from GameDev.tv's Complete Unity 3D course. I extended the original FPS prototype into a portfolio-focused game, with an emphasis on gameplay architecture, reliability, and player experience.

### What I changed

| System | Improvements beyond the course |
| --- | --- |
| Game state | Explicit Playing, Victory, and Game Over states, with deterministic resolution of simultaneous win/loss conditions. |
| Enemy lifecycle | Centralized damage, death, and enemy-count handling to prevent duplicate updates and incorrect victory triggers. |
| Enemy navigation | Improved NavMesh movement, jump/link traversal, and destination update efficiency. |
| Player architecture | Separated player health, gameplay control, and HUD responsibilities using events. |
| Weapon and pickup systems | Improved configuration validation, firing consistency, weapon switching, and pickup consumption logic. |
| User interface | Redesigned HUD, Main Menu, Game Over, Pause, and Victory screens with keyboard and controller navigation. |
| Settings | Configurable display, graphics, audio, keyboard/mouse, and controller preferences. |
| Presentation and audio | Enhanced arena lighting, URP materials and shaders, camera and weapon feedback, and state-aware music transitions. |

### Evidence of development

Compared with the official course version, all 14 original gameplay script counterparts have been modified or replaced. The project now contains 58 project-specific runtime C# scripts, excluding third-party assets and Editor tooling.

- [Original GameDev.tv course source](https://gitlab.com/GameDevTV/CompleteUnity3D/v4/course/sharp-shooter)
- [My before-and-after Git history](https://github.com/RONIBRO3D/Sharp_Shooter/compare/813e317...fe2c7b0)

### Development approach and credits

I directed the project's design decisions, requirements, iterative refinements, and playtesting. AI-assisted coding tools supported implementation, refactoring, and debugging.

The original project foundation is credited to GameDev.tv and instructor Stephen Hubbard. Unity Starter Assets and other third-party resources remain credited to their respective creators.
