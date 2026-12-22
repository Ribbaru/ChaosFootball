using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using System.Linq;
using System.Collections.Generic;

public static class AzureBaySetup
{
    const string Dir = "Assets/AzureBay/";
    static readonly Dictionary<string,string> Palette = new Dictionary<string,string> {
        {"Bay_Lawn","#59B447"},
        {"Bay_Mint","#77C950"},
        {"Bay_Chalk","#FFF6D9"},
        {"Bay_Blue","#3659E6"},
        {"Bay_Red","#F44546"},
        {"Bay_Navy","#263458"},
        {"Bay_Trim","#415379"},
        {"Bay_Sand","#F3BD88"},
        {"Bay_Stone","#FFD49E"},
        {"Bay_Clay","#C78365"},
        {"Bay_Sea","#379ED2"},
        {"Bay_Foam","#85DCE2"},
        {"Bay_Pine","#64954F"},
        {"Bay_Lime","#98BA47"},
        {"Bay_Bark","#865344"},
        {"Bay_Rock","#978A91"},
        {"Bay_Ridge","#6779A5"},
        {"Bay_Mist","#989DC8"},
        {"Bay_Gold","#FFB333"},
    };
    [MenuItem("Tools/ChaosFootball/Add Azure Bay")]
    static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var roots = SceneManager.GetActiveScene().GetRootGameObjects();
        GameObject Root(string n) => roots.FirstOrDefault(g => g.name == n);
        var blue = Root("GoalBlue");
        var red = Root("GoalRed");
        var env = Root("Environment");
        var field = env ? env.transform.Find("Field") : null;
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"AzureBay.fbx");
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (Root("AzureBay")) { Debug.LogWarning("AzureBay уже есть в сцене."); return; }
        Debug.Log($"GoalBlue: {blue}");
        Debug.Log($"GoalRed: {red}");
        Debug.Log($"Environment: {env}");
        Debug.Log($"Field: {field}");
        Debug.Log($"Model: {model}");
        Debug.Log($"Shader: {shader}");
        if (!blue || !red || !field || !model || !shader)
        { Debug.LogError("Проверьте GoalBlue, GoalRed, Environment/Field, URP и Assets/AzureBay/AzureBay.fbx."); return; }
        Vector3 axis = blue.transform.position - red.transform.position;
        axis.y = 0;
        if (Mathf.Abs(axis.magnitude - 61) > .5f)
        { Debug.LogError("Ожидается 61 м между центрами триггеров."); return; }
        var center = (blue.transform.position + red.transform.position)*.5f;
        center.y = field.position.y;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
        var parts = go.GetComponentsInChildren<MeshRenderer>();
        MeshRenderer Part(string n) => parts.FirstOrDefault(r => r.name == n);
        var pitch = Part("Pitch");
        var end = Part("BlueEnd");
        if (!pitch || !end || parts.Any(r => r.sharedMaterials.Any(m => !m || !Palette.ContainsKey(m.name))))
        {
            Object.DestroyImmediate(go);
            Debug.LogError("Проверьте стандартный импорт материалов FBX с исходными именами.");
            return;
        }
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.RegisterCreatedObjectUndo(go,"Add Azure Bay");
        Undo.RecordObject(go.transform,"Align");
        var tr = go.transform;
        tr.localScale *= 60f / Mathf.Max(pitch.bounds.size.x,pitch.bounds.size.z);
        Vector3 side = end.bounds.center - pitch.bounds.center;
        side.y = 0;
        tr.rotation = Quaternion.FromToRotation(side,axis)*tr.rotation;
        tr.position += center - pitch.bounds.center;
        PrefabUtility.RecordPrefabInstancePropertyModifications(tr);
        if (!AssetDatabase.IsValidFolder(Dir+"Materials"))
            AssetDatabase.CreateFolder("Assets/AzureBay","Materials");
        Material Paint(Material source)
        {
            string path = Dir+"Materials/"+source.name+".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m) return m;
            ColorUtility.TryParseHtmlString(Palette[source.name],out var color);
            m = new Material(shader);
            m.SetColor("_BaseColor",color);
            m.SetFloat("_Smoothness",.10f);
            AssetDatabase.CreateAsset(m,path);
            return m;
        }
        foreach(var r in parts)
        {
            Undo.RecordObject(r,"Paint");
            r.sharedMaterials = r.sharedMaterials.Select(Paint).ToArray();
            PrefabUtility.RecordPrefabInstancePropertyModifications(r);
        }
        foreach(Transform child in env.transform)
        {
            if (child.name!="Field" && child.name!="Wall" && child.name!="RedW" && child.name!="BlueW") continue;
            var old = child.GetComponent<MeshRenderer>();
            if (!old) continue;
            Undo.RecordObject(old,"Hide blockout");
            old.enabled=false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(old);
        }
        Undo.CollapseUndoOperations(group);
        Selection.activeGameObject=pitch.gameObject;
        Debug.Log("Azure Bay добавлена. Проверьте совпадение стен с коллайдерами перед сохранением.");
    }
}
