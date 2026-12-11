import pathlib

base = next(pathlib.Path("MORION/Library/PackageCache").glob("com.unity.render-pipelines.universal*/Shaders"))
out = pathlib.Path("MORION/Assets/Morion/Art/Shaders")
out.mkdir(parents=True, exist_ok=True)

inp = (base / "LitInput.hlsl").read_text(encoding="utf-8")
inp = inp.replace("UNIVERSAL_LIT_INPUT_INCLUDED", "MORION_WIND_LIT_INPUT_INCLUDED")
old = "half _DetailNormalMapScale;"
assert old in inp
inp = inp.replace(old, old + "\nhalf _SwayAmp;\nhalf _SwayHeight;", 1)
(out / "MorionWindLitInput.hlsl").write_text(inp, encoding="utf-8")

fwd = (base / "LitForwardPass.hlsl").read_text(encoding="utf-8")
fwd = fwd.replace('#include "LitInput.hlsl"', '#include "MorionWindLitInput.hlsl"', 1)
vertex_old = "    VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);"
assert vertex_old in fwd
sway = (
    "    // MORION wind sway in WORLD space (FBX local axes/units vary wildly per mesh):\n"
    "    // bend weight from world height above ground (field meshes sit at y=0), gusts by world XZ phase.\n"
    "    VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);\n"
    "    float swayW = saturate(vertexInput.positionWS.y / max(_SwayHeight, 0.001));\n"
    "    float swayPh = dot(vertexInput.positionWS.xz, float2(0.37, 0.29));\n"
    "    float swayBend = swayW * swayW;\n"
    "    vertexInput.positionWS.x += sin(_Time.y * 1.7 + swayPh) * _SwayAmp * swayBend;\n"
    "    vertexInput.positionWS.z += cos(_Time.y * 1.32 + swayPh * 1.27) * _SwayAmp * 0.7 * swayBend;\n"
    "    vertexInput.positionCS = TransformWorldToHClip(vertexInput.positionWS);"
)
fwd = fwd.replace(vertex_old, sway, 1)
(out / "MorionWindLitForwardPass.hlsl").write_text(fwd, encoding="utf-8")

lit = (base / "Lit.shader").read_text(encoding="utf-8")
lit = lit.replace('Shader "Universal Render Pipeline/Lit"', 'Shader "Morion/WindLit"', 1)
cut = '        _Cutoff("Alpha Cutoff", Range(0.0, 1.0)) = 0.5'
assert cut in lit
lit = lit.replace(cut, cut + '\n\n        _SwayAmp("Wind Amount", Range(0.0, 0.5)) = 0.05\n        _SwayHeight("Wind Height", Float) = 1.0', 1)
lit = lit.replace(
    '#include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"',
    '#include "MorionWindLitForwardPass.hlsl"', 1)
lit = lit.replace(
    '#include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"',
    '#include "MorionWindLitInput.hlsl"', 1)
(out / "MorionWindLit.shader").write_text(lit, encoding="utf-8")
print("written", sorted(p.name for p in out.glob("MorionWind*")))
