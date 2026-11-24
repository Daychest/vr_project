using UnityEngine;
using UnityEngine.InputSystem;

[System.Serializable]
public struct Location
{
    public Texture2D panorama;
    public GameObject ring;
}

public class Main : MonoBehaviour
{
    public Material skyboxMaterial;
    public Location[] locations;

    int currentLocationIndex = 0;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        //if (Keyboard.current != null &&
        //    Keyboard.current.spaceKey.wasPressedThisFrame)
        //{
        //    currentPanoramaIndex++;
        //    if (currentPanoramaIndex >= panoramas.Length)
        //    {
        //        currentPanoramaIndex = 0;
        //    }
        //    SwitchSkybox(currentPanoramaIndex);
        //}
    }

    public void switchLocation(int locationIndex)
    {
        locations[currentLocationIndex].ring.SetActive(false);

        currentLocationIndex = locationIndex;
        switchSkybox(locations[locationIndex].panorama);
        locations[locationIndex].ring.SetActive(true);
    }

  

    public void switchSkybox(Texture2D panorama)
    {
        skyboxMaterial.SetTexture("_MainTex", panorama);
        RenderSettings.skybox = skyboxMaterial;

        // Update reflections
        DynamicGI.UpdateEnvironment();
    }
}
