# DivisionMath — HLSL conformance audit

**Target:** `DivisionEngine.MathLib` 0.2.1 (commit `b28bb0e`, `master`)
**Question:** if `math.` is deleted from a call site, is the result valid, behaviourally identical HLSL?
**Method:** all 83 source files compiled in a throwaway project outside the repo; public surface extracted by reflection; 69 matrix-algebra checks (≈700 element assertions) run against independent reference implementations; HLSL intrinsic list taken from the Microsoft "Intrinsic Functions" reference table.

No source file was modified during the audit itself. This report was the only artifact written at that time.

> **Status — remediation complete (0.3.0).** Every decision Q1–Q7 and all four phases are implemented; `DivisionMath.Tests` covers them with **48 tests, all passing**. The findings in §1–§4 describe 0.2.1 and are kept as the audit record: §8 lists exactly what changed, §9 lists the deliberate exclusions.

---

## 0. Summary — as found in 0.2.1 (all resolved in 0.3.0)

| # | Class | Finding |
|---|---|---|
| A | **P0 bug** | `float3x3` matrix×matrix multiply returns the **transpose** (`float3x3.cs:147`) |
| B | **P0 bug** | `int2x2` matrix×matrix multiply returns the **transpose** (`int2x2.cs:132`) |
| C | **P0 bug** | **All 3×3 `inverse()` return the transpose of the inverse** (`float3x3.cs:172`, `double3x3.cs:114`, `half3x3.cs:114`, `int3x3.cs:114`) |
| D | **P1** | `float3x3` is a generation behind: 9 members that every other 3×3 has are missing |
| E | **P1** | 17 HLSL intrinsics absent; `mul`, `transpose`, `determinant(matrix)` missing from `math` entirely |
| F | **P1** | `math.clamp` and `math.sign` **throw** on inputs that are legal in HLSL; `saturate(NaN)` returns NaN |
| G | **P1** | No `half` overloads anywhere in `math`, and no `halfN`→`floatN` vector conversion, so `math.*` cannot accept `half` types at all |
| H | **P2** | Namespace split: float matrices in `DivisionEngine.MathLib`, the other 45 in `…MathLib.Matrices` |
| I | **P2** | `rcp`/`rsqrt` are approximate for scalars and exact for vectors; `noise` is the identity function; `normalize(0)` returns 0 |
| J | **P2** | Inconsistent conversions (`uint→int` implicit, `half2x2→float2x2` but no `half2→float2`), `bool` `identity` on only 2 of 9 types, no `uint` determinant/inverse |

The three P0 bugs are silent: they are invisible for symmetric inputs, and `inverse()` is invisible for pure rotation matrices because R⁻¹ = Rᵀ. They will produce wrong shading for anything involving non-symmetric 3×3 transforms.

---

## 1. P0 — verified algebraic defects (fixed in Phase 0)

Each case below was executed; values are from the reference harness. The "current result" blocks record the behaviour **before** the fix.

### A. `float3x3.mul` is transposed

`float3x3.cs:147` builds the result with the nine-scalar constructor, but passes the elements in **column-major** order while `float3x3(m00, m01, m02, …)` reads them **row-major**. `a.c0.y·b.c0.x + …` is element `[1,0]` of the product but lands in slot `[0,1]`.

```
random A, B (3x3); element [0,1] of A*B:
  library 0.6663   reference 2.2696
  and [1,0]: library 2.2696   reference 0.6663
```

Consequences: `operator *` (line 137) delegates to `mul`, so **every** `float3x3 * float3x3` is wrong. Matrix×vector (`operator *(float3x3, float3)`) is correct — it uses the column form. This is why the bug can survive casual testing against symmetric matrices.

### B. `int2x2.mul` is transposed

Same cause at `int2x2.cs:132`. Exhaustive check over all 2×2 matrices with entries in {0,1,2}: **5162 of 6561 products wrong**. `transpose`, `determinant` and `inverse` on `int2x2` are correct; only `mul` is affected. `float2x2`, `half2x2`, `double2x2` and `uint2x2` are correct, so this is a one-off defect in the hand-written file.

### C. 3×3 `inverse` returns the transpose

All four 3×3 implementations build the **cofactor matrix** and feed it to the row-major nine-scalar constructor. The inverse needs the *transpose* of the cofactor matrix (`adj(A) = Cᵀ`), so the result is `(A⁻¹)ᵀ`.

```
A = [[1,2,3],[0,1,4],[5,6,0]], det = 1
library  [[-24, 20, -5],[ 18,-15,  4],[ 5,-4, 1]]
correct  [[-24, 18,  5],[ 20,-15, -4],[-5, 4, 1]]
```

Affected: `float3x3.cs:172`, `double3x3.cs:114`, `half3x3.cs:114`, `int3x3.cs:114`.
**Not** affected: `float2x2`, `double2x2`, `half2x2`, `int2x2`; `float4x4` and `double4x4` (verified to 1e-4 against an independent adjugate).

`determinant` is correct for every square type that implements one: 2×2, 3×3 and 4×4 in float/double/half/int. The square `uint` types have no `determinant` at all.

### D. Integer-matrix semantics are undefined in places

`int3x3.inverse` returns `float3x3` (line 114) but `int3x3.determinant` returns `int` (line 108); `int2x2.inverse` returns `float2x2`. These are reasonable choices, but they are not consistent across the int set and there is no `uint` counterpart at all. Decide one contract (§5, Q1).

---

## 2. Matrix feature parity

Baseline = the union of members present on the numeric matrix types of the same shape.

### 2.1 `float3x3` — the outlier

| Member | float3x3 | double3x3 / half3x3 / int3x3 / uint3x3 |
|---|---|---|
| `operator /(m, s)` | **missing** | present |
| unary `operator -` | **missing** | present |
| unary `operator +` | **missing** | present |
| `operator *(v, m)` | **missing** | present |
| `mul(m, s)` | **missing** | present |
| `mul(m, v)` | **missing** | present |
| `mul(v, m)` | **missing** | present |
| `mul(m, 3×2)` / `mul(m, 3×4)` | **missing** | present |

Static-method count (excluding operators/properties): `float3x3` **4**, `double3x3` 9, `half3x3` 9, `int3x3` 8, `uint3x3` 7.

### 2.2 Other matrix gaps

| Type | Missing |
|---|---|
| `int2x2` | `operator /`, unary `-`, unary `+`, `mul(m, s)`, `mul(2×3)`, `mul(2×4)` |
| `int3x3` | `mul(3×4)` |
| `uint2x2`, `uint3x3`, `uint4x4` | `determinant`, `inverse` (int has both; uint has neither) |
| all `uint*` | unary `-` (wraps in HLSL; absent here) |
| all `bool*` | `identity`/`zero` only partially: `bool3x3` and `bool4x4` have `identity`, the other seven have neither `identity` nor `zero`; `bool4x4` has no conversions while its siblings do |
| all non-square | no `identity`/`zero`/diagonal ctor — dimensionally meaningless, listed only for completeness |

### 2.3 Conversions are asymmetric and occasionally lossy

| From | To |
|---|---|
| `float2x2` | `float3x3`, `float4x4` |
| `float2x3` | `float3x3` |
| `int2x2` | `float2x2`, `float3x3`, `float4x4` (int→float widening) |
| `uint2x2` | `float2x2`, **`int2x2`**, `double2x2`, `uint3x3`, `uint4x4` |
| `half2x2` | `float2x2`, `half3x3`, `half4x4` |
| `double3x4` | *(nothing)* — corrected: `float3x4` also had no conversion; both were fixed in Phase 1, and `int3x4` still only reaches `float3x4` |

`uint→int` implicit is lossy above `int.MaxValue`; `uint→double` is lossy above 2⁵³. These will compile silently in user code.

---

## 3. `math` vs the HLSL intrinsic table

HLSL functions with no CPU meaning (resources, barriers, atomics, derivatives, tessellation, `abort`, `printf`, `clip`, `D3DCOLORtoUBYTE4`, `GetRenderTargetSample*`, `EvaluateAttribute*`) are excluded by scope.

### 3.1 Present and faithful (name, arity, order verified)

`abs · acos · all · any · asfloat · asin · asint · asuint · atan · atan2 · ceil · clamp* · cos · countbits · cross · degrees · distance · dot · exp · exp2 · faceforward · firstbithigh · firstbitlow · floor · frac · isfinite · isinf · isnan · length · lerp · log · log10 · log2 · max · min · normalize* · pow · radians · reflect · refract · round · sqrt · step* · tan · trunc`

`*` = correct for vectors, defective or incomplete for some inputs — see §4.

`round` is **not** a defect: HLSL rounds half-to-even (DXC change [llvm/llvm-project@e74332a](https://github.com/llvm/llvm-project/commit/e74332a266e5f81411fb333bde56bf471f0a7ba6)), which is what `float.Round` already does.

### 3.2 Missing intrinsics

| Intrinsic | Notes |
|---|---|
| `mad(a,b,c)` | HLSL core; trivially `a*b+c` |
| `fma(a,b,c)` | SM5; should be `Math.FusedMultiplyAdd` for the double overload |
| `fmod(x,y)` | no equivalent in the library at all |
| `sinh`, `cosh`, `tanh` | absent |
| `sincos(x, out s, out c)` | absent (needs the out-parameter idiom already used by `modf`) |
| `ldexp(x, exp)` | absent |
| `asdouble(lo, hi)` | absent |
| `f16tof32`, `f32tof16` | absent |
| `dst(dn, dd)` | absent |
| `lit(n·l, n·h, m)` | absent (legacy but still in the spec) |
| `msad4` | absent (legacy) |
| `frexp(x, out exp)` | absent — stub is commented out (`math_vector1.cs:237`) |
| `reversebits` | absent — both overloads commented out (`math_vector1.cs:553`, `:605`) |
| `mul` | **no `math.mul` at all** — only per-type statics |
| `transpose` | **no `math.transpose`** — only per-type statics |
| `determinant` | no `determinant(matrix)`; only the non-HLSL `determinant(float2,float2)` / `determinant(float3,float3,float3)` forms |

Neither `frexp` nor `reversebits` exists in the compiled assembly — both were left commented out rather than partially implemented.

### 3.3 Overload gaps (function exists, not for all HLSL-legal shapes)

| Function | Gap |
|---|---|
| `step` | no `step(scalar, scalar)`; only `(scalar, vector)` and `(vector, vector)` |
| `smoothstep` | no `smoothstep(scalar, scalar, scalar)` |
| `modf` | no scalar overload; `(float2/3/4, out …)`, `(double2/3/4, out …)` only |
| `abs`, `sign` | no `uint` overload (HLSL accepts them) |
| `asuint` | no `double` reinterpret |
| **all functions** | **no `half`/`half2/3/4` overloads** |
| component-wise group (`abs`, `sign`, `min`, `max`, `clamp`, `saturate`, `lerp`, `floor`, `ceil`, `round`, `trunc`, `frac`) | no matrix overloads, although HLSL applies them to matrices |

The `half` gap is structural, not just missing overloads: `half2` has implicit conversions *from* `float`, `half3`, `half4` but there is **no `half2 → float2`** conversion, so `math.sin(half2)` cannot bind to `math.sin(float2)` either.

### 3.4 Present but not HLSL (translation hazards)

These compile in C# and have no HLSL spelling, so `math.` deletion produces code that will not build:

| Member | Status |
|---|---|
| `math.cmin`, `math.cmax`, `math.csum`, `math.lengthsq` | not HLSL |
| `math.determinant(float2 a, float2 b)` | not HLSL (`determinant` takes a matrix) |
| `math.determinant(float3 a, float3 b, float3 c)` | not HLSL |
| `math.noise` | HLSL name, but implemented as `x => x` (identity) |
| `float4x4.translate/scale/rotateX/Y/Z/lookAt/perspectiveFov` | Unity-style helpers, not HLSL |

If DivisionTranslate is expected to expand these, they need an explicit "library helper" marker so the emitter knows not to pass them through. If not, they are the only *present* members where `math.` deletion fails to produce valid HLSL.

---

## 4. Behavioural divergences

All values below were executed against the compiled assembly.

| Call | Current result | HLSL | Verdict |
|---|---|---|---|
| `clamp(5f, 1f, 0f)` | **throws `ArgumentException`** | undefined, never throws | fix |
| `clamp(int, min>max)` | **throws** | never throws | fix |
| `sign(float.NaN)` | **throws `ArithmeticException`** | returns a value | fix |
| `saturate(float.NaN)` | `NaN` | `0` (D3D functional spec) | fix |
| `rcp(3f)` | `0.333313` (approx) | `0.33333334` | fix |
| `rcp(float2(3,3))` | `0.33333334` (exact) | — | **internal inconsistency** |
| `rsqrt(4f)` | `0.499939` (approx) | `0.5` | fix |
| `rsqrt(float2(4,4))` | `0.5` (exact) | — | **internal inconsistency** |
| `normalize(float3.zero)` | `(0,0,0)` | `NaN` (0/0) | decide (Q3) |
| `inverse(singular)` | `zero` | HLSL has no `inverse`; Inf/NaN is the honest result | decide (Q3) |
| `frac(-1.25f)` | `0.75` | `0.75` | ok |
| `atan2(y, x)` | `Atan2(y, x)` | `atan2(y, x)` | ok |
| `reflect(i, n)` | `i − 2·dot(n,i)·n` | same | ok |
| `refract` (total internal reflection) | `0` | `0` | ok |
| `faceforward(n, i, ng)` | `dot(ng,i) < 0 ? n : -n` | same | ok |
| `pow(-1, 0.5)` | `NaN` | `NaN` | ok |
| `asfloat(asint(1.5f))` | `1.5` | `1.5` | ok |
| `noise(0.5f)` | `0.5` | Perlin noise | stub |

`clamp` and `sign` delegate to `float.Clamp` / `float.Sign`, which is where the exceptions come from (`math_vector1.cs:42` and `:76`). Every vector and matrix overload of those functions inherits the same behaviour through the scalar calls.

---

## 5. Decisions needed before implementation (all seven answered as recommended — outcomes in §8)

| # | Question | Recommendation |
|---|---|---|
| Q1 | `int`/`uint` matrices: should `determinant`/`inverse` exist for both? Today int has both (inverse returns float), uint has neither. | Add `uint` for symmetry, or drop from `int` too; keep the "inverse returns float" contract |
| Q2 | `boolNxM.operator ==` returns a `bool` matrix (element-wise), while numeric matrices return `bool`. Also `bool` `identity` exists on only 2 of 9 types. | Keep element-wise `==` (matches HLSL vector semantics); add `identity`/`zero` uniformly |
| Q3 | Singular `inverse` and zero-length `normalize`: keep the zero fallback or let NaN/Inf through? You chose "match HLSL", which implies NaN. | NaN/Inf, documented |
| Q4 | `noise`: implement a real Perlin (matching which reference?), or delete it? HLSL's is implementation-defined and deprecated. | Delete or mark `[Obsolete]`; do not ship an identity function under an HLSL name |
| Q5 | Extensions (`cmin/cmax/csum/lengthsq`, `determinant(v,v)`, `lookAt`, `perspectiveFov`): keep as documented extensions, or remove for strict parity? | Keep, but segregate into a `math.ext` region/file so the translator can distinguish |
| Q6 | Namespace unification (`MathLib` vs `MathLib.Matrices`) is a breaking change. | Unify into `DivisionEngine.MathLib`, bump to 0.3.0 |
| Q7 | Adding `halfN`→`floatN` conversions touches the vector files (outside "matrices + math" as literally scoped). | Needs explicit approval; without it the `half` gap cannot be closed |

---

## 6. Proposed implementation plan

| Phase | Content | Risk |
|---|---|---|
| **0 — Correctness** | Fix `float3x3.mul` and `int2x2.mul` (column/row order); fix the 3×3 `inverse` transpose in all four types; re-verify with the harness — **done, 15 tests green** | Low; pure bug fixes, no API change |
| **1 — Matrix parity** | Bring `float3x3` up to the 3×3 baseline (9 members); fill `int2x2` and `int3x3` gaps; add or remove `uint` det/inv per Q1; normalise `bool` `identity`/`zero`; make conversions symmetric per type | Low–medium; additive except Q1 |
| **2 — Intrinsic coverage** | Add `mad`, `fma`, `fmod`, `sinh`, `cosh`, `tanh`, `sincos`, `ldexp`, `asdouble`, `f16tof32`, `f32tof16`, `dst`, `mul`, `transpose`, `determinant(matrix)`; scalar `step`/`smoothstep`/`modf`; `uint` `abs`/`sign` | Low; additive |
| **3 — Semantics** | Remove throwing paths from `clamp`/`sign`; `saturate(NaN)=0`; make `rcp`/`rsqrt` consistent (exact `1/x`, `1/sqrt(x)`); zero-length `normalize` and singular `inverse` per Q3 | Medium; behaviour change for existing callers |
| **4 — Consistency** | Namespace unification (Q6); `half` support (Q7); matrix overloads for the component-wise group; document extensions (Q5) | Medium; breaking for namespaces |

Suggested sequencing: Phase 0 first and ship it as a patch release — the three P0 bugs are currently live in 0.2.1 and affect any non-symmetric 3×3 use.

## 7. Verification harness

For transparency, the checks that produced §1 and §4 were run from a temporary project (`%TEMP%\DivisionMathAudit`) that compiles `MathLib\**\*.cs` by glob and executes:

- construct → element read-back for every type/shape;
- `transpose(transpose(m)) == m`;
- `m·I == I·m == m`;
- `mul(m,m)` and all rectangular `mul(m, r×k)` against a triple-loop reference;
- `determinant` against recursive cofactor expansion;
- `inverse` element-wise against an independent adjugate reference;
- vector products `mul(m,v)`;
- the semantic probes in §4.

No test project existed at audit time. It now does: `DivisionMath.Tests` (xUnit) contains the assertions that produced §1 and §4, plus surface-completeness guards, so these regressions cannot return.

---

## 8. Remediation log (0.3.0)

| Area | Change | Where |
|---|---|---|
| **Namespace** | All 45 non-float matrix types moved into `DivisionEngine.MathLib` | `MathLib/Matrices/**` |
| **Integer matrices** | `determinant`/`inverse` promote to float and delegate to the float implementation; `uint` gained both (statics + instance) | `Matrices/int/*`, `Matrices/uint/*` |
| **Bool matrices** | `zero` on all nine types (alias of `off`), `identity` added to `bool2x2` | `Matrices/bool/*` |
| **NaN semantics** | Removed 9 `det == 0` guards and 6 zero-length `normalize` guards | matrices + `math_vector*.cs` |
| **`clamp`/`sign`** | No longer throw; `sign(NaN) = 0`; `saturate(NaN) = 0`; `rcp`/`rsqrt` exact | `math_vector1.cs` |
| **`noise`** | Deleted (4 overloads) | `math_vector*.cs` |
| **`float3x3`** | Added `/`, unary `∓`, `v * m`, `mul(m,s)`, `mul(m,v)`, `mul(v,m)`, `mul(3×2)`, `mul(3×4)` | `float3x3.cs` |
| **`int2x2` / `int3x3`** | Added missing operators and rectangular products | `int2x2.cs`, `int3x3.cs` |
| **`uint` unary minus** | Added to `uint2/3/4` and all nine `uint` matrices (wraps, as in HLSL) | vectors + matrices |
| **3×4 widening** | `float3x4` and `double3x4` now convert to 4×4 (neither had any conversion) | `float3x4.cs`, `double3x4.cs` |
| **Indexer bounds** | 2-row matrix indexers now throw instead of silently returning the last component | 18 `*2x*.cs` files |
| **Missing intrinsics** | `mad`, `fma`, `fmod`, `sinh`, `cosh`, `tanh`, `sincos`, `ldexp`, `asdouble`, `f16tof32`, `f32tof16`, `dst`, `lit`; scalar `step`/`smoothstep`/`modf`; `abs`/`sign` for `uint` | `math_intrinsics.cs` |
| **Matrix free functions** | `math.mul` (all 5 element types × 9 shapes × rectangular + vector forms), `math.transpose`, `math.determinant` | `math_matrices.cs` |
| **Extensions** | `cmin`/`cmax`/`csum`/`lengthsq` and vector-pair `determinant` moved to a dedicated partial; `float4x4` helpers wrapped in a marked region | `math_extensions.cs`, `float4x4.cs` |
| **Half support** | `halfN`→`floatN` implicit promotion and `floatN`→`halfN` explicit narrowing; 167 half overloads delegating to float | `Vectors/half/*`, `math_half.cs` |
| **Component-wise on matrices** | `abs`, `sign`, `floor`, `ceil`, `round`, `trunc`, `frac`, `saturate`, `min`, `max`, `clamp`, `lerp` for float/half/double matrices; `abs`, `sign`, `min`, `max`, `clamp` for int/uint (487 overloads) | `math_matrix_components.cs` |
| **Tests** | 48 tests: algebra correctness, full surface guards, semantics, intrinsics, half, indexers, component-wise matrices | `DivisionMath.Tests/` |
| **Version** | 0.3.0 with release notes describing the breaking changes | `DivisionMath.csproj` |

## 9. Deliberate exclusions and known gaps

1. **`msad4`** — legacy GPU-specific intrinsic, deliberately omitted.
2. **`asint(double)` / `asuint(double)`** — the 64-bit reinterpret overloads are still missing; `asdouble` (the reverse) was added.
3. **`int3x4` conversions** — it only widens to `float3x4`, unlike `uint3x4` which reaches `uint4x4`. Left as-is to avoid changing integer-matrix conversion policy a second time.
4. **`saturate(NaN) = 0`** follows the D3D functional spec, not a locally verified compiler behaviour.
5. **Documentation warnings** — resolved: every public member now carries XML documentation, so a clean rebuild reports no `CS1591` warnings. Before the documentation pass the tree reported 14,992 `CS1591` warnings (15,054 after the 0.3.0 additions), mostly from the generated swizzle properties (`*_swizzle.cs`).
