# DIsolated (`com.egorlin.disolated`)

A fast, lightweight, zero-reflection dependency injection container for **Unity 6000.3+** designed for modular feature isolation and IL2CPP performance.

## Features

- **Blazing Fast on IL2CPP** — Near hand-written (`new`) resolution speed and minimal per-container memory footprint.
- **Zero-Reflection by Default** — Built-in Roslyn source generator compiles constructor factories at build time, with automatic reflection fallback when needed.
- **Scoped Encapsulation** — Organize features into hierarchical or isolated containers that expose only their public contracts while keeping internals private.
- **Pure Constructor Injection** — Explicit, testable dependencies without runtime field/property scanning or hidden `MonoBehaviour` reflection.
- **Zero-Lock Release Runtime** — Built for Unity's main-thread model with zero synchronization overhead in production builds.
- **Explicit Opt-In Lifecycle** — Native Unity `PlayerLoop` hooks (`IBootstrap`, `ITickable`, `ILateTickable`, `IDisposable`) that only track what you bind — zero hidden cost for pure-data scopes.
- **Zero-Cost Development Safety** — Circular dependency detection, graph validation, main-thread guards, and reflection-fallback tracking in Editor & Development builds, completely compiled out in Release.
- **Unity Inspector Integration** — Drop-in `MonoContext` entrypoint with polymorphic `[SerializeReference]` dependency selection.

---

## Requirements & Installation

- **Unity:** `6000.3` or newer
- **Required package:** [`com.egorlin.collections`](https://github.com/egorlin/com.egorlin.collections.git)

Add both packages to your project's `Packages/manifest.json`:

```json
{
  "dependencies": {
    "com.egorlin.collections": "https://github.com/egorlin/com.egorlin.collections.git#1.0.1",
    "com.egorlin.disolated": "https://github.com/egorlin/com.egorlin.disolated.git#1.3.0"
  }
}
```

---

## Quick Start

### 1. Basic `DiContainer` Usage

```csharp
using System.Collections.Generic;
using EgorLin.DIsolated.Core;
using EgorLin.DIsolated.Core.Extensions;

var root = new DiContainer();

// Singletons, transients, and pre-built instances
root.BindSingleton<AudioService, IAudioService>();
root.BindTransient<SpawnEnemyCommand>();
root.BindInstance(gameConfig);

// Multi-contract binding (up to 4 contracts without array allocation)
root.BindSingleton<SaveService, ISaveService, IBootstrap, IDisposable>();

root.Build();

var audio = root.Resolve<IAudioService>();
if (root.TryResolve<ISaveService>(out var save))
{
    // ...
}

// Resolve all local bindings for a contract in registration order
IEnumerable<IAudioService> allAudio = root.Resolve<IEnumerable<IAudioService>>();

// Tear down when done (triggers IDisposable lifecycle bindings)
root.Dispose();
```

**Resolution semantics:**
- `Resolve<T>()` returns the **last** registered binding in the container, or walks parent scopes if not found locally.
- `Resolve<IEnumerable<T>>()` returns **all** bindings for `T` in registration order from the current container **only** (does not bubble to parent scopes).

---

### 2. Installers & Isolated Scopes (`reExport`)

Use `Installer<TDerived>` to organize bindings into the target container, or `InstallerIsolated<TDerived>` to encapsulate a feature inside its own child container:

```csharp
using EgorLin.DIsolated.Core;
using EgorLin.DIsolated.Core.Extensions;
using EgorLin.DIsolated.Installers;

public sealed class InventoryInstaller : InstallerIsolated<InventoryInstaller>
{
    public override void InstallBindings(DiContainer diContainer)
    {
        // Public bindings: forwarded to the outer container when reExport == true
        diContainer.BindSingleton<InventoryService, IInventoryService>();
    }

    public override void InstallIsolated(DiContainer diContainer)
    {
        // Private bindings: stay inside this isolated child container only
        diContainer.BindSingleton<InventoryInternalCache>();
    }
}
```

Choose how the isolated scope is exposed with `reExport`:

```csharp
// reExport: true (default when omitted)
// Creates a child container, forwards public InstallBindings to `root`
// (excluding lifecycle contracts IBootstrap/ITickable/ILateTickable/IDisposable),
// keeps InstallIsolated private, and builds the child scope.
InventoryInstaller.Install(root);

// reExport: false
// Creates a completely private child container: nothing is forwarded to `root`.
// Returns the child DiContainer handle so you can resolve from it and dispose it directly.
DiContainer featureScope = InventoryInstaller.Install(root, reExport: false);
```

- Forwarded bindings keep the exporting child container as their singleton/construction owner.
- Lifecycle contracts (`IBootstrap`, `ITickable`, `ILateTickable`, `IDisposable`) are **never** forwarded to the outer container, so each isolated scope owns its own lifecycle.
- Use `Installer<TDerived, TDependency>` when passing configuration/dependencies via `Install(container, dependencies)`.

---

### 3. `MonoContext` (Scene Entrypoint)

Attach a subclass of `MonoContext` to a scene `GameObject` to serialize `IDependency` assets/configs via `[SerializeReference]` (`[SubclassSelector]`) and install your composition root in `Awake()`:

```csharp
using EgorLin.DIsolated.Contexts;
using EgorLin.DIsolated.Core;

public sealed class GameplayContext : MonoContext
{
    protected override void Install(DiContainer diContainer)
    {
        InventoryInstaller.Install(diContainer);
    }
}
```

---

### 4. Lifecycle Interfaces

Implement any of these interfaces and bind the service to the interface contract to participate in Unity's `PlayerLoop`:

| Interface | Method | PlayerLoop Phase |
| --- | --- | --- |
| `IBootstrap` | `void Boot()` | `Update` (runs once on first tick after `Build()`) |
| `ITickable` | `void Tick()` | `Update` |
| `ILateTickable` | `void LateTick()` | `PreLateUpdate` |
| `IDisposable` | `void Dispose()` | `Update` (after `DiContainer.Dispose()`) |

> Containers with no lifecycle bindings skip lifecycle runner registration entirely on `Build()`.

---

## Zero-Reflection Source Generation

`Analyzers/com.egorlin.disolated.CodeGen.dll` runs automatically in Unity and generates direct constructor factories registered at startup.

**Automatically discovered:**
- Concrete types passed to `DiContainer.Bind*` / `Resolve*` / `TryResolve*`
- `Installer<T>` and `InstallerIsolated<T>` subclasses

**Explicit hints (for dynamic/reflection binds or closed generics):**
- `[GenerateConstructor]` on a concrete class/struct
- `[GenerateClosedGeneric(typeof(MyStateHandle<>))]` on an installer/setup method
- `GeneratedConstructors.Require<MyStateHandle<PlayerState>>()`

**Verifying zero reflection fallbacks in Editor/Development builds:**

```csharp
using EgorLin.DIsolated.CodeGen;

CodeGenDiagnostics.LogReflectionFallbacks = true;
// Inspect CodeGenDiagnostics.ReflectionFallbackTypes to catch any missed types
```

---

## Editor & Development Diagnostics

Wrapped in `#if UNITY_EDITOR || DEVELOPMENT_BUILD` so **Release builds pay zero runtime cost**:

- **Circular dependency detection:** Throws `ExceptionCircularDependency` with the full cycle chain (e.g. `A -> B -> A`).
- **Main-thread ownership guard:** Detects cross-thread `Bind` / `Resolve` calls against the container's owner thread.
- **Contract validation:** Non-generic `Bind` / `BindInstance` verifies `contract.IsAssignableFrom(concrete)`.
- **Graph validation (`container.Validate()`):** Conditional (`UNITY_EDITOR` / `DEVELOPMENT_BUILD`) recursive check of the binding graph before runtime.
- **Safety warnings:** Logs warnings for transient lifecycle bindings and resolves after `Dispose()`.
- **Reflection fallback tracking:** `CodeGenDiagnostics.ReflectionFallbackTypes`.

---

## Performance

Measured in **one single Release Linux IL2CPP player** (`Unity 6000.3.10f1`, 3 interleaved repeats, 10 scopes / 89 bindings, **no manual `Reserve()` capacity hints** on DIsolated):

### With Source Generator

![Benchmarks with Source Generator](Documentation~/images/benchmarks-source-generator.png)

### Without Source Generator (Reflection)

![Benchmarks without Source Generator](Documentation~/images/benchmarks-no-source-generator.png)

<details>
<summary>Exact benchmark numbers (median of 3 interleaved repeats)</summary>

#### With Source Generator
| Container | Build App (`ms/app`) | Warm Singleton (`ns/op`) | Scope Depth 3 (`ns/op`) | Warm Transient (`ns/op`) | Create Systems (`ns/op`) | Full Memory (`KB/app`) |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| `Manual (new)` *(baseline)* | 0.072 | 133 | 133 | 1,414 | 1,473 | 10.4 |
| **`DIsolated`** | **0.099** | 183 | 196 | 464 | 982 | **14.1** |
| **`DIsolated (Isolated)`** | 0.150 | **171** | **181** | 508 | 1,084 | 20.3 |
| `SparseInject` | 0.832 | 272 | 343 | **451** | **957** | 221.5 |
| `ManualDi` | 0.192 | 273 | 336 | 1,279 | 1,599 | 27.3 |
| `VContainer` | 0.507 | 465 | 744 | 1,347 | 1,477 | 73.8 |
| `Reflex*` *(partial SG)* | 0.685 | 375 | 370 | 1,971 | 2,320 | 83.7 |
| `Extenject` *(no SG)* | 1.202 | 1,481 | 1,705 | 10,055 | 8,915 | 96.9 |

#### Without Source Generator (Reflection)
| Container | Build App (`ms/app`) | Warm Singleton (`ns/op`) | Scope Depth 3 (`ns/op`) | Warm Transient (`ns/op`) | Create Systems (`ns/op`) | Full Memory (`KB/app`) |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| `Manual (new)` *(baseline)* | 0.072 | 133 | 133 | 1,414 | 1,473 | 10.4 |
| **`DIsolated`** | **0.098** | 177 | **165** | 1,389 | 1,778 | **13.8** |
| **`DIsolated (Isolated)`** | 0.156 | **175** | 173 | 1,431 | 1,834 | 20.2 |
| `SparseInject` | 1.095 | 289 | 323 | **1,087** | **1,399** | 222.3 |
| `ManualDi` | 0.472 | 281 | 343 | 6,550 | 5,500 | 44.4 |
| `VContainer` | 0.970 | 465 | 721 | 2,439 | 2,235 | 75.2 |
| `Reflex` | 0.668 | 372 | 369 | 2,157 | 2,487 | 85.0 |
| `Extenject` | 1.202 | 1,481 | 1,705 | 10,055 | 8,915 | 96.9 |

</details>

---

## Optional Capacity Hints

For hot-path container creation, you can pre-size internal storage before binding:

```csharp
var container = new DiContainer(capacity: 32);
// or:
container.Reserve(capacity: 32, slotCapacity: 24);
container.ReserveForwarded(capacity: 64);
```

---

## Building the Source Generator

If you modify anything under `CodeGen~/`, rebuild and copy `Analyzers/com.egorlin.disolated.CodeGen.dll` via:

```bash
./CodeGen~/build.sh
```
