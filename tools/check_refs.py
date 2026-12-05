# AKIM - generic tip kullanimlarinin gercekten tanimli olup olmadigini kontrol eder.
# Services.Get<X>(), AddComponent<X>(), GetComponent<X>() gibi cagrilardaki X'ler
# projede tanimli mi, yoksa Unity/.NET tipi mi diye bakar.
import os, re, sys

ROOT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "Assets", "_Project")

# projede tanimli olmayan ama gecerli olan tipler
KNOWN_EXTERNAL = {
    "SpriteRenderer", "TrailRenderer", "ParticleSystem", "Transform", "RectTransform",
    "Camera", "Canvas", "CanvasGroup", "CanvasScaler", "GraphicRaycaster", "Image",
    "Button", "Text", "MeshRenderer", "MeshFilter", "Collider", "Light2D", "Volume",
    "VolumeProfile", "Bloom", "Vignette", "ChromaticAberration", "AudioListener",
    "EventSystem", "StandaloneInputModule", "InputSystemUIInputModule", "AudioSource",
    "TextMeshPro", "TextMeshProUGUI", "TMP_Text", "Sprite", "Texture2D", "Material",
    "GameObject", "MonoBehaviour", "ScriptableObject", "SceneAsset", "Mesh",
    "UniversalAdditionalCameraData", "UniversalRenderPipelineAsset", "Renderer2DData",
    "Object", "T", "Entry", "Blade", "Tween", "Vector2", "Vector3", "Color",
    "LineRenderer", "TrailRenderer", "CanvasGroup", "Volume", "Camera", "Light2D",
    "Drone", "MonoBehaviour", "Transform", "Rigidbody2D", "Collider2D",
}

def main() -> int:
    defined = set()
    files = []
    for dirpath, _, names in os.walk(ROOT):
        for n in names:
            if n.endswith(".cs"):
                files.append(os.path.join(dirpath, n))

    sources = {}
    for f in files:
        src = open(f, encoding="utf-8").read()
        sources[f] = src
        for m in re.finditer(r'\b(?:class|struct|interface|enum)\s+(\w+)', src):
            defined.add(m.group(1))

    missing = {}
    pattern = re.compile(r'\b(?:Services\.Get|Services\.Register|Services\.Unregister|'
                         r'AddComponent|GetComponent|GetComponentInChildren|GetComponents|'
                         r'GetComponentsInChildren|CreateInstance|LoadAssetAtPath|CreateOrLoad)'
                         r'\s*<\s*([\w\.]+)\s*>')

    for f, src in sources.items():
        rel = os.path.relpath(f, os.path.dirname(ROOT)).replace("\\", "/")
        for m in pattern.finditer(src):
            name = m.group(1).split(".")[-1]
            if name in defined or name in KNOWN_EXTERNAL:
                continue
            missing.setdefault(name, set()).add(rel)

    print(f"{len(defined)} tip tanimli, {len(files)} dosya tarandi.")
    if missing:
        print("\nTANIMI BULUNAMAYAN TIPLER:")
        for name, where in sorted(missing.items()):
            print(f"  - {name}  ->  {', '.join(sorted(where))}")
        return 1

    print("Tum generic tip kullanimlari ya projede tanimli ya da bilinen Unity tipi.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
