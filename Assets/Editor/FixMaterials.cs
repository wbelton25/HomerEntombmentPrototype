using UnityEditor;
using UnityEngine;

public class FixMaterials : MonoBehaviour
{
    [MenuItem("Homer/Fix All Materials and Setup")]
    static void FixAllMaterials()
    {
        Debug.Log("========== FIXING MATERIALS ==========");

        // Ensure Materials folder exists
        if (!AssetDatabase.IsValidFolder("Assets/Materials"))
        {
            AssetDatabase.CreateFolder("Assets", "Materials");
            Debug.Log("✅ Created Materials folder");
        }

        // Find best shader
        Shader shader = FindBestShader();
        Debug.Log($"Using shader: {shader.name}");

        // Create materials
        Material wallMat = CreateMaterial("WallMaterial", shader, Color.gray);
        Material floorMat = CreateMaterial("FloorMaterial", shader, new Color(0.8f, 0.8f, 0.6f));
        Material exitMat = CreateMaterial("ExitMaterial", shader, Color.green, true);
        Material bartMat = CreateMaterial("BartMaterial", shader, Color.red);

        Debug.Log("✅ Materials created in Assets/Materials/");

        // Fix prefabs
        FixPrefab("Assets/Prefabs/Wall.prefab", wallMat);
        FixPrefab("Assets/Prefabs/Floor.prefab", floorMat);
        FixPrefab("Assets/Prefabs/MazeExit.prefab", exitMat);
        FixPrefab("Assets/Prefabs/Bart.prefab", bartMat);

        // Fix any existing objects in scene
        FixSceneMaterials(wallMat, floorMat, exitMat);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("========== MATERIALS FIXED ==========");
        Debug.Log("✅ Now press Play to test! The maze should have gray walls and tan floor.");
    }

    static Shader FindBestShader()
    {
        // Try different shaders in order of preference
        string[] shaderNames = new string[]
        {
            "Universal Render Pipeline/Lit",
            "Standard",
            "Diffuse",
            "Mobile/Diffuse"
        };

        foreach (string shaderName in shaderNames)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader != null && !shader.name.Contains("Hidden"))
            {
                return shader;
            }
        }

        // Absolute fallback
        return Shader.Find("Diffuse");
    }

    static Material CreateMaterial(string name, Shader shader, Color color, bool emissive = false)
    {
        string path = $"Assets/Materials/{name}.mat";

        // Delete existing if present
        if (AssetDatabase.LoadAssetAtPath<Material>(path) != null)
        {
            AssetDatabase.DeleteAsset(path);
        }

        Material mat = new Material(shader);
        mat.color = color;

        if (emissive && mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * 2f);
        }

        AssetDatabase.CreateAsset(mat, path);
        Debug.Log($"✅ Created {name} at {path}");
        return mat;
    }

    static void FixPrefab(string path, Material mat)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab)
        {
            var renderer = prefab.GetComponent<Renderer>();
            if (renderer)
            {
                renderer.sharedMaterial = mat;
                EditorUtility.SetDirty(prefab);
                Debug.Log($"✅ Fixed material on {prefab.name}");
            }
        }
    }

    static void FixSceneMaterials(Material wallMat, Material floorMat, Material exitMat)
    {
        // Fix walls in scene
        var maze = GameObject.Find("Maze");
        if (maze)
        {
            var renderers = maze.GetComponentsInChildren<Renderer>();
            foreach (var r in renderers)
            {
                if (r.gameObject.name.StartsWith("Wall"))
                {
                    r.sharedMaterial = wallMat;
                }
                else if (r.gameObject.name == "Floor")
                {
                    r.sharedMaterial = floorMat;
                }
                else if (r.gameObject.name == "MazeExit")
                {
                    r.sharedMaterial = exitMat;
                }
            }
            Debug.Log($"✅ Fixed {renderers.Length} materials in scene");
        }
    }
}
