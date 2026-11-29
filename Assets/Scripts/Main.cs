using NUnit.Framework;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor.MemoryProfiler;
using UnityEngine;
using UnityEngine.InputSystem;

[System.Serializable]
public struct LocationOld
{
    public Texture2D panorama;
    public GameObject ring;
}

[System.Serializable]
public class Location
{
    public Texture2D panorama;
    public string fileName;
    public List<Connection> connections;

    public Location()
    {
        this.connections = new List<Connection>();
    }
}

public class Connection
{
    public Location location;
    public Vector2 offset;

    public Connection(Location location, Vector2 offset)
    {
        this.location = location;
        this.offset = offset;
    }
}

public class Main : MonoBehaviour
{
    public float ringHeight = 2;

    public Material skyboxMaterial;
    public LocationOld[] locationsOld;

    public List<Location> locations = new List<Location>();

    int currentLocationIndex = 0;

    public string[] panoramaNames;
    public Texture2D[] panoramaTextures;

    public List<GameObject> rings = new List<GameObject>();
    public GameObject ringObject;
    public GameObject player;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        string folderPath = Path.Combine(Application.dataPath, "Panoramas");

        string[] files = Directory.GetFiles(folderPath, "*.jpg");

        panoramaNames = new string[files.Length];
        panoramaTextures = new Texture2D[files.Length];

        for (int i = 0; i < files.Length; i++)
        {
            Location location = new Location();
            location.fileName = Path.GetFileNameWithoutExtension(files[i]);

            byte[] imageData = File.ReadAllBytes(files[i]);

            Texture2D texture = new Texture2D(2, 2);
            texture.LoadImage(imageData);

            location.panorama = texture;

            locations.Add(location);
        }

        Debug.Log($"Loaded {panoramaNames.Length} panoramas.");

        foreach (Location location1 in locations)
        {
            foreach (Location location2 in locations)
            {
                if (location1.fileName == location2.fileName)
                {
                    continue;
                }

                Vector2 offset = getDistanceVector(location1.fileName, location2.fileName);
                location1.connections.Add(new Connection(location2, offset));
            }
        }

        loadLocation(locations[0]);
    }


    public static Vector2 getDistanceVector(string point1, string point2)
    {
        string[] coords1 = point1.Split(',');
        string[] coords2 = point2.Split(',');

        double lat1 = double.Parse(coords1[0], CultureInfo.InvariantCulture);
        double lon1 = double.Parse(coords1[1], CultureInfo.InvariantCulture);

        double lat2 = double.Parse(coords2[0], CultureInfo.InvariantCulture);
        double lon2 = double.Parse(coords2[1], CultureInfo.InvariantCulture);

        double radLat1 = lat1 * Mathf.Deg2Rad;
        double radLat2 = lat2 * Mathf.Deg2Rad;
        double radLon1 = lon1 * Mathf.Deg2Rad;
        double radLon2 = lon2 * Mathf.Deg2Rad;

        double earthRadius = 6371000.0;

        double dLat = radLat2 - radLat1;
        double dLon = radLon2 - radLon1;

        double avgLat = (radLat1 + radLat2) / 2.0;

        float x = (float)(dLon * earthRadius * System.Math.Cos(avgLat));
        float y = (float)(dLat * earthRadius);

        return new Vector2(x, y);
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
        //locations[currentLocationIndex].ring.SetActive(false);

        //currentLocationIndex = locationIndex;
        //switchSkybox(locations[locationIndex].panorama);
        //locations[locationIndex].ring.SetActive(true);
    }


    public void loadLocation(Location location)
    {
        setSkybox(location.panorama);

        rings.Clear();
        foreach (Connection connection in location.connections)
        {
            GameObject ring = Instantiate(ringObject);
            ring.transform.position = new Vector3(connection.offset.x, ringHeight, connection.offset.y);
            ring.transform.LookAt(player.transform);
            rings.Add(ring);
        }
    }




    public void setSkybox(Texture2D panorama)
    {
        skyboxMaterial.SetTexture("_MainTex", panorama);
        RenderSettings.skybox = skyboxMaterial;

        // Update reflections
        DynamicGI.UpdateEnvironment();
    }
}
