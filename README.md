# DivisionMath

[![NuGet](https://img.shields.io/nuget/v/NorthRoc.DivisionMath?label=NuGet&logo=nuget)](https://www.nuget.org/packages/NorthRoc.DivisionMath/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NorthRoc.DivisionMath?label=Downloads&logo=nuget)](https://www.nuget.org/packages/NorthRoc.DivisionMath/)
[![Tests](https://img.shields.io/github/actions/workflow/status/NorthRocStudios/DivisionMath/ci.yml?branch=master&label=tests)](https://github.com/NorthRocStudios/DivisionMath/actions/workflows/ci.yml)

**A cross-platform math library for CPU and GPU that uses the same code everywhere.**

> **AI Disclaimer:** This project was generated with DeepSeek Harness V4.1 Flash. DivisionMath is developed by [NorthRoc Studios](https://northroc.org/about/), an AI computer graphics research studio. Development is human-directed and uses DeepSeek Harness for code generation and testing.

DivisionMath is part of the [Division Engine](https://github.com/NorthRocStudios/DivisionEngine) ecosystem. It is built for a future library, [DivisionCompute](https://github.com/NorthRocStudios/DivisionCompute). Together, these two libraries will replace [ComputeSharp](https://github.com/Sergio0694/ComputeSharp) and enable cross-platform builds of Division Engine.

Unlike ComputeSharp, DivisionMath is designed for 1:1 parity math operations on the CPU and GPU with DivisionCompute. Write your math once, run it on the CPU for tooling and gameplay, then run the same code on the GPU for compute workloads.

## Why DivisionMath?

Math code often gets duplicated: one version for the CPU, another for the GPU. DivisionMath aims to remove that split. The API is designed to be familiar, portable, and dependency-free, so the same vector and matrix operations can move between CPU and GPU code with minimal friction.

## Features

- **Same API on CPU and GPU** — write once, use everywhere.
- **Full swizzling support** — `.xyz`, `.rgb`, `.xy`, and other familiar swizzles.
- **No external dependencies** — lightweight and easy to drop into any project.
- **Cross-platform** — built for modern .NET.
- **CPU/GPU parity** — designed to pair with DivisionCompute for consistent results.
- **MIT licensed** — free to use in open-source and commercial projects.

## Installation

DivisionMath is available on NuGet:
https://www.nuget.org/packages/NorthRoc.DivisionMath/

Install via the .NET CLI:

```bash
dotnet add package NorthRoc.DivisionMath
```

Or add it directly to your `.csproj`:

```xml
<PackageReference Include="NorthRoc.DivisionMath" Version="*" />
```

## Verification

DivisionMath is developed against an HLSL conformance audit rather than by manual spot-checking. The audit asks one question — if `math.` is deleted from a call site, is the result valid, behaviourally identical HLSL? — and answers it with 69 matrix-algebra checks (~700 element assertions) run against independent reference implementations.

The audit document is kept as a historical record in [docs/HLSL_AUDIT.md](docs/HLSL_AUDIT.md): §8 is the remediation log, and §9 lists the known gaps and deliberate exclusions. It found three silent algebraic defects in 0.2.1, all fixed in 0.3.0:

- `float3x3` matrix × matrix multiply returned the transpose.
- `int2x2` matrix × matrix multiply returned the transpose — 5162 of 6561 products wrong.
- All four 3×3 `inverse()` implementations returned the transpose of the inverse.

All three are invisible for symmetric inputs, and the `inverse()` defect is invisible for pure rotation matrices because R⁻¹ = Rᵀ. They are now pinned by the 48-test suite in `DivisionMath.Tests`, which also guards the public surface of all 54 matrix types:

```bash
dotnet test
```

CI runs that suite on Windows and Linux for every push and pull request to `master`.

The xUnit, coverlet and test SDK references in `DivisionMath.Tests` are test-only. The published package contains no `PackageReference` at all.

## Project Status

DivisionMath is part of the larger Division Engine toolchain. It is under active development, with the goal of providing a consistent math layer for CPU tooling and GPU compute shaders. Keep an eye on DivisionCompute for the runtime side of the CPU/GPU story.

## Related Projects

- [Division Engine](https://github.com/NorthRocStudios/DivisionEngine)
- [DivisionCompute](https://github.com/NorthRocStudios/DivisionCompute)
- [ComputeSharp](https://github.com/Sergio0694/ComputeSharp) — inspiration for the C#-to-HLSL workflow.

## License

DivisionMath is licensed under the **MIT License**. See [LICENSE.txt](LICENSE.txt) for details.

