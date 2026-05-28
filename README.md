
# Vehicle Example

This project is aimed at creating 'sandbox' game to test the following Godot 4 3D Game features

This demo/sandbox is inspired by old PS1 "Twisted Metal" game, as well as some techniques used in Half-Life 1 and Couter-Strike 1.6

* Basic Car Physics using VehicleBody3D
* Car auto-driving - bsic, later - maybe using some Neural Network architectures
* Main Menu and HUD creation, game pausing and restarting
* Using Paths for creating track
* Using 3D Terrain plugin
* Creating Weapns - HitScan and Particle ones
* Using Godot Particles, Sprites and Decals for creating different effects - explosions, bullet holes, water etc.
* Models importing - planning to make this using Free/OpenSource Software, like awesome Blender and Krita
* Physics

Some art being used is downloaded from free art sites like opengameart.org or https://open3dmodel.com , some is created by me using Blender, Krita and StableDiffusion

## C# Rewrite

This fork ports the project-owned runtime gameplay scripts from GDScript to Godot C#:

* Game state, HUD, menu, world events, player vehicle and camera behavior
* AI car path following, drones, enemy detection, health and damage handling
* Hitscan, projectile, grenade, missile, explosion, barrel and target logic
* Runtime scene references and the `Events` autoload now point at C# scripts

Third-party addons and their bundled examples are kept as vendored dependencies.

Build the C# assembly with:

```sh
dotnet build VehicleSample.csproj
```

## 3D Pixel Art Shader

The project includes a 3D pixel-art post-process shader at `shaders/3d-pixel-art.gdshader`, adapted from:

https://godotshaders.com/shader/3d-pixel-art/

The reusable overlay scene is `effects/pixel_art_overlay.tscn`, and it is instanced under the player camera in `vehicles/cruiser.tscn` and `lc_80.tscn`.

The shader source is GPL-3.0 as published on Godot Shaders; the rest of the project keeps its existing licensing unless noted otherwise.
