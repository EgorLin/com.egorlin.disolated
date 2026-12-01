# AGENTS.md

## What this repo is
`com.egorlin.disolated` ("DIsolated") is a single Unity **package**, not a standalone project. It is one of several sibling packages under `ToolsSources/`, linked into the Unity project at the sandbox root by `Packages/manifest.json` (`"com.egorlin.disolated": "file:../ToolsSources/com.egorlin.disolated"`).

- To compile/verify, open the **sandbox root** project (`/home/none/Projects/tools_sandbox`) in Unity 6000.3. There is no lint script and no CI in this repo.
- Tests live in `Tests/` (EditMode + PlayMode) and use Unity Test Framework + `com.unity.test-framework.performance`. Run via the Test Runner window, or headless: `Unity -batchmode -projectPath <sandbox> -runTests -testPlatform EditMode -testResults results.xml` (use `PlayMode` for the player/IL2CPP-capable suite).
- The root `.csproj`/`.sln` files are Unity/Rider-generated; never edit them by hand.

## Assemblies
- `Runtime/` → asmdef `com.egorlin.disolated`, root namespace `EgorLin.DIsolated`.
- `Editor/` → asmdef `com.egorlin.disolated.Editor`, Editor-only, empty root namespace, references the Runtime asmdef by GUID.
- Runtime depends on `com.egorlin.collections` (`EgorLin.Collections.Unsafe.FastList`) via GUID `035131e8c8163ea18905903ca60fc32d`. `package.json` `dependencies` is intentionally empty — don't infer deps from it; they only resolve inside the sandbox project.
- Commit a `.meta` for every new file/folder. asmdefs link by GUID, so never rename or regenerate `.meta` GUIDs.

## Architecture (not obvious from filenames)
- **`DiContainer` (`Runtime/Core`):** Parent-linked scope backed by dense arrays (`_localDescriptors`, `_slots`, `_forwarded`) and an open-addressed Fibonacci-hashed `IntPtrIntMap` (`Runtime/Core/IntPtrIntMap.cs`) keyed by `RuntimeTypeHandle.Value` (`TypeMeta<T>.Id` / `TypeRegistry.GetId(Type)`).
- **`BindingDescriptor` & `BindingDescriptorCache` (`Runtime/Core`):** Shared immutable descriptors (`CachedDescriptor<TContract, TConcrete>`, `TransientDescriptor<TContract, TConcrete>`, `InstanceDescriptor<TContract>`) cache a direct `Func<DiContainer, object>` factory per contract/concrete/kind pair.
- **Resolution semantics:** `Resolve` picks the **last** registered binding (last bind wins) and otherwise delegates to `_parent`. `IEnumerable<T>` (exactly `IEnumerable<>`) resolves **all** bindings for `T` in registration order via zero-reflection `TryResolveTypedArray` / `TryResolveArray<TElement>` and does **not** bubble to the parent. `Reserve` / `ReserveForwarded` pre-size internal storage.
- **`InstallerIsolated<T>`:** Creates a child container and optionally re-exports its bindings (`Install(outer, reExport: true)`) via `ForwardedRef` (keeping the exporting child as singleton/factory owner), **skipping** lifecycle types `IBootstrap`, `ITickable`, `ILateTickable`, `IDisposable`.
- **Lifecycle (`Runtime/LifeCycle`):** Runs by injecting `RunnerLifeCycleDiContainer` into Unity's `PlayerLoop.Update` (`IBootstrap`, `ITickable`, `IDisposable`) and `PreLateUpdate` (`ILateTickable`). Registered from `RunnerLifeCyclePlayerMode` (runtime) and `RunnerLifeCycleEditorMode` (`#if UNITY_EDITOR`). `Build()` skips lifecycle registration when a container has no lifecycle bindings.
- **Editor / Development diagnostics (`#if UNITY_EDITOR || DEVELOPMENT_BUILD`):** Compiled out completely in Release builds for zero overhead (`Runtime/Core/DiContainerDiagnostics.cs`, `ExceptionCircularDependency`):
  - Circular-dependency detection (`ResolutionCycleGuard`) during construction.
  - Main-thread ownership guard (`_ownerThreadId`).
  - Non-generic `Bind` / `BindInstance` contract assignability checks.
  - `DiContainer.Validate()` recursive binding graph verification (`[Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]`).
  - Warnings for transient lifecycle bindings and resolve-after-`Dispose()`.
  - `CodeGenDiagnostics.ReflectionFallbackTypes` / `LogReflectionFallbacks` tracking types that fall back to reflection.
- **Zero-reflection codegen (`CodeGen~/`):** Roslyn `IIncrementalGenerator` compiled into `Analyzers/com.egorlin.disolated.CodeGen.dll` (built via `CodeGen~/build.sh`; its `.meta` carries `RoslynAnalyzer`). Discovers concrete types from `DiContainer.Bind*/Resolve*` calls, `Installer<T>`/`InstallerIsolated<T>` subclasses, `[GenerateConstructor]`, `[GenerateClosedGeneric]`, and `GeneratedConstructors.Require<T>()` hints. Generated providers self-register via `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` (and `[InitializeOnLoadMethod]` in Editor), calling `GeneratedConstructors.Register`. `FactoryConstructorDependencies` prefers generated factories and falls back to reflection (Mono expression compile / IL2CPP `ConstructorInfo.Invoke`). Rebuild the DLL after editing `CodeGen~/`.

## Tests
- `Tests/Fixtures` (`com.egorlin.disolated.Tests.Fixtures`) holds shared test types + `LifecyclePump`.
- `Tests/EditMode/Correctness` locks behavioral contracts (`DiContainerFaDStyleTests`, `DiagnosticsAndLateTickableTests`, etc.); `Tests/EditMode/Performance` holds `[Performance]` benchmarks; `Tests/PlayMode` covers real PlayerLoop lifecycle and runs in a standalone Player for IL2CPP verification.
- Runtime exposes internals to the test assemblies via `Runtime/AssemblyInfo.cs` (`InternalsVisibleTo`).
- Package test assemblies are only discovered when the host manifest lists `"com.egorlin.disolated"` under `"testables"`.

## Conventions / gotchas
- `Editor/Serialization` is a vendored fork of `MackySoft.SerializeReferenceExtensions`. Public names intentionally misspell "Candiate" (`TypeCandiateService`, `ITypeCandiateProvider`) — do not "fix" them.
- Editor namespaces are `Editor.Serialization*`; Runtime serialization uses `EgorLin.DIsolated.Serialization`.
- Two different extension classes are both named `ExtensionsDiContainer`: `EgorLin.DIsolated.Core.Extensions` (fluent `Bind*` helpers) and `EgorLin.DIsolated.Installers.Extensions` (dependency binding).
- Releases are `package.json` version bumps plus a matching git tag (`X.Y.Z`); commit messages use the form `up to X.Y.Z`.
