# Infected V2 skill VFX

Editable Particle System prefabs: `Assets/Effects/Infected/Prefabs`.
Library: `Assets/Resources/Effects/InfectedVfxLibrary.asset`.
The library is assigned to `InfectedVersion2.prefab` and `Player_V2.prefab`; older ability components can load the same library from Resources.

| Skill | Prefabs | Playback |
| --- | --- | --- |
| Fever | Fever_Cast, Fever_Projectile, Fever_Impact | Cast charge at the right hand; projectile follows replicated FeverPosition; impact plays from the authority impact RPC. |
| Infectious Trail | Trail_Charge, Trail_Segment | Charge follows windup; ground mist follows replicated marks, synchronizes existing mark age and expires with each mark. |
| Paralysis | Paralysis_Scream, Paralysis_Hand, Paralysis_Impact | Scream burst on activation; blue particles at both hand bones while the charge is armed; hit burst on a valid empowered strike. |
| Outbreak | Outbreak_Charge, Outbreak_Burst, Outbreak_Aura | Charge during windup; activation burst and persistent aura during Outbreak; existing body shell remains available. |

## Editing

Open an individual prefab in Prefab Mode. Adjust Emission, Start Color, Start Size, Color over Lifetime and Shape. Keep `Play On Awake` disabled: `InfectedVfxInstance` starts effects after positioning them. Looping effects stop emitting and allow existing particles to fade. One-shot effects remove themselves after their particle lifetime.

Materials use an HDRP-compatible Particle Unlit Shader Graph with particle vertex color and radial procedural textures. The graph is adapted from Unity's HDRP `ParticleSystemShaderSamples/ParticleUnlit` sample; its Particle Vertex Color subgraph is copied from the Unity Shader Graph package template. No remote asset downloads are needed.

`OUTBREAK > VFX > Build Infected Skill Prefabs` deliberately rebuilds the default library and overwrites manual changes to those VFX prefabs. Use `Validate Infected Skill Prefabs` to check saved assets without rebuilding. `Render Infected Skill Previews` writes isolated previews to `Artifacts/InfectedVFX` using a temporary preview scene and restores the original render pipeline.

## Multiplayer and validation

Gameplay still uses Fusion authority ticks and existing collision queries. Particles have no colliders, no particle collision modules and no NetworkObject. Continuous effects read replicated ability timers; hit effects use existing or dedicated authority-to-client RPCs. Hand effects compensate for the imported model's bone scale.

Checks performed: C# compilation, all 11 prefab references and particle materials, collider-free setup, playback settings, hand world scale, stop/detach behavior, age synchronization of trail particles, and rendered previews. Live Host/Client playtesting in the actual map remains necessary to judge brightness, first-person visibility and network timing.

No scream audio is synthesized or attached. A separately supplied AudioClip can be added to the activation prefab later.

When sharing with teammates, commit the library, prefabs, materials, textures, Shader Graph/subgraph, runtime scripts, editor builder, updated character prefabs and all corresponding `.meta` files together.
