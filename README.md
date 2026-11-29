# המעבדה (hamaabada)

סימולטור מעבדת תיקונים בעברית: מחשבים נייחים, מחשבים ניידים, קונסולות, בקרים וטלפונים.
Unity 6000.6.8f1 · URP · Windows (Mono) · Linux · Android (IL2CPP, ARM64).

- דף הורדה: https://israelb014.github.io/hamaabada/
- גרסאות: https://github.com/israelb014/hamaabada/releases

## בנייה
```
tools/run.sh setup BuildTools.Setup        # pipelines, materials, fonts, scene
tools/run.sh icon BuildTools.Icon           # app icon rendered from the 3D scene
tools/run.sh bake LabBuilder.Bake           # lightmaps and probes
tools/run.sh linux BuildTools.BuildLinux -buildTarget Linux64
tools/run.sh windows BuildTools.BuildWindows -buildTarget Win64
tools/build_android.sh                      # keystore outside the repo
tools/test_linux.sh -testflow               # full self test on the Linux player
tools/package.sh
```
Source art: `tools/fetch_assets.py` (CC0 downloads), `tools/make_textures.py`, `tools/make_audio.py`, Blender scripts in `tools/blender/`.
