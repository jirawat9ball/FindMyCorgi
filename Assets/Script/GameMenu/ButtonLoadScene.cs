using UnityEngine;
using UnityEngine.UI;

public class ButtonLoadScene : MonoBehaviour
{
    public SceneObject sceneObject;
    Button button;

    private void Start()
    {
        button = GetComponent<Button>();
        if (button != null)
        {
            button.onClick.AddListener(() => {
                if (sceneObject == null)
                {
                    Debug.LogError("[ButtonLoadScene] sceneObject is null on " + gameObject.name);
                    return;
                }
                Gamemanager.Instance.sceneObject = sceneObject;
                string sceneToLoad = !string.IsNullOrEmpty(sceneObject.Zone) ? sceneObject.Zone : sceneObject.SceneName;
                Gamemanager.Instance.AddSceneGame(sceneToLoad);
                Debug.Log($"[ButtonLoadScene] โหลดฉาก: {sceneObject.SceneName} โซน: {sceneObject.Zone} (ซีน: {sceneToLoad})");
            });
        }
    }
}
