# ColonySim

A small technical demo exploring **Addressables streaming into DOTS/ECS** and
**multiplayer with Netcode for Entities**.

Colonists are deployed into a shared arena by connected players. Each colonist
type's visual prefab is streamed in on demand through `EntityPrefabReference`
and released again once no colonist of that type is alive, while the simulation
itself runs as Netcode ghosts replicated from the host.
