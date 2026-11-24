using UnityEngine;
using UnityEngine.InputSystem;

struct Location
{
    Texture2D panorama;
    GameObject ring;
}

public class Main : MonoBehaviour
{
    public Material skyboxMaterial;
    public Texture2D[] panoramas;



    int currentPanoramaIndex = 0;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (Keyboard.current != null &&
            Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            currentPanoramaIndex++;
            if (currentPanoramaIndex >= panoramas.Length)
            {
                currentPanoramaIndex = 0;
            }
            SwitchSkybox(currentPanoramaIndex);
        }
    }

    public static void switchLocation(int locationIndex)
    {

    }

  

    public void SwitchSkybox(int index)
    {
        if (index < 0 || index >= panoramas.Length)
            return;

        skyboxMaterial.SetTexture("_MainTex", panoramas[index]);

        RenderSettings.skybox = skyboxMaterial;

        // Update reflections
        DynamicGI.UpdateEnvironment();
    }
}
