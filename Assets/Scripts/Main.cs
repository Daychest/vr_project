using JetBrains.Annotations;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Networking;

[System.Serializable]
public class Country
{
    public string displayName;
    public string folderName;
    public Texture2D flagTexture;
    public List<Location> locations;
    public Country()
    {
        this.locations = new List<Location>();
    }
}

[System.Serializable]
public class Location
{
    public Texture2D panorama;
    public string fileName;
    [SerializeReference] public List<Connection> connections;
    public StreetViewValues streetViewValues;

    public Location()
    {
        this.connections = new List<Connection>();
    }
}

[System.Serializable]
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

[System.Serializable]
public class StreetViewValues
{
    public float latitude;
    public float longitude;
    public float fov;
    public float heading;
    public float pitch;
    public float rotation;
}

[System.Serializable]
public class ButtonState
{
    public string text = null;
    public Color color = Color.gray;
    public Country country = null;
    public Action<GameObject> interactFunction;
    public bool interactable = false;
    public bool correct = false;
    public bool wrong = false;
    public float targetScale = 1;
    public GameObject button;
    public int position;
}

[System.Serializable]
public class RoomState
{
    public List<ButtonState> buttonStates;
    public Texture2D panorama = null;
    public bool slideCountryButtons = false;

    public RoomState()
    {
        this.buttonStates = new List<ButtonState>();
    }
}

[System.Serializable]
public class ButtonTransition
{
    GameObject button;
    public float targetAngle;
    public Vector3 targetPosition;
}

[System.Serializable]
public enum ThingType
{
    BUTTON, PANORAMA, RING
}

[System.Serializable]
public enum ButtonType
{
    TEXT, START, COUNTRY, NEXT
}

[System.Serializable]
public class Thing
{
    public ThingType thingType;
    public bool hasScaling = false;
    public float targetScale = 1;
    public GameObject gameObject = null;
    public float rotationOffset = 0;
    public float targetRotationOffset = 0;
    public bool inAnimation = false;
    public int buttonPos = 0;
    public ButtonType buttonType = ButtonType.TEXT;
    public bool deleteAtRotationEnd = false;
    public bool delete = false;
    public Country country;
}

[System.Serializable]
public class State
{
    public float buttonCount = 3;
    public Location currentLocation;
    public Country currentCountry;
    public Texture2D currentPanorama;
    public bool exposureInAnimation = false;
    public bool exposureDarkening = false;
    public float exposure = 1;
}

public class Main : MonoBehaviour
{
    //Initialize stuff
    public TextMeshPro debugText;

    public LayerMask interactionLayer;
    public GameObject interactor;
    public Material skyboxMaterial;
    public GameObject ringObject;
    public GameObject player;
    public GameObject table;
    public GameObject topBox;
    public GameObject continueButton;
    public GameObject restartButton;
    public GameObject startButton;
    public GameObject quitButton;
    public GameObject countryButtonObject;
    public GameObject buttonObject;
    public Texture2D menuPanorama;

     
    public List<Country> countries = new List<Country>();
    public List<Country> quizCountries = new List<Country>();
    public List<GameObject> countryButtons = new List<GameObject>();
    public List<GameObject> buttons = new List<GameObject>();
    public List<ButtonState> buttonStates = new List<ButtonState>();
    public List<GameObject> newButtons = new List<GameObject>();
    public List<ButtonTransition> buttonTransitions = new List<ButtonTransition>();

    public State state = new State();
    
    
    

    public List<GameObject> rings = new List<GameObject>();
    public List<Thing> things = new List<Thing>();

    public float debugRotationSpeed;

    public float ringHeight;

    public float rotationAngle;

    public float distanceMultiplier;

    public int startLocation;
    public int optionCount;
    public float buttonSpacing;
    public int quizLength;
    public float expandedButtonScale;
    public float expandedRingScale;
    public float expansionSpeed;
    public float rotationSpeed;
    public float exposureSpeed;
    public float rotationSnapBound;
    public float positionSnapBound;
    public float exposureSnapBound;


    Camera mainCamera;
    int correctAnswers = 0;
    bool transitioning = false;
    public float markerSize;
    public float markerExpandedSize;


    IEnumerator LoadPanoramas()
    {
        string folderPath = Path.Combine(
    Application.streamingAssetsPath,
    "Panoramas"
);

        string outputPath = Path.Combine(folderPath, "panoramas.txt");

        if (Directory.Exists(folderPath))
        {
            string[] files = Directory.GetFiles(
                folderPath,
                "*",
                SearchOption.AllDirectories
            );

            // Keep only JPG files and convert to relative paths
            string[] relativePaths = files
                .Where(file => Path.GetExtension(file).Equals(
                    ".jpg",
                    StringComparison.OrdinalIgnoreCase
                ))
                .Select(file => Path.GetRelativePath(folderPath, file))
                .ToArray();

            File.WriteAllLines(outputPath, relativePaths);

            Debug.Log($"Found {relativePaths.Length} JPG files.");
            Debug.Log($"Saved to: {outputPath}");
        }

        string[] panoramaFiles;

        // Android: Get filenames from a separate manifest
        string manifestPath = Path.Combine(folderPath, "panoramas.txt");

        using (UnityWebRequest request = UnityWebRequest.Get(manifestPath))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("Failed to load panorama manifest: " + request.error);
                yield break;
            }

            panoramaFiles = request.downloadHandler.text
                .Split(new[] { '\r', '\n' },
                System.StringSplitOptions.RemoveEmptyEntries);
        }

        foreach (string file in panoramaFiles)
        {
            string fileName = Path.GetFileNameWithoutExtension(file);

            string imagePath = Path.Combine(folderPath, file);

            using (UnityWebRequest request = UnityWebRequestTexture.GetTexture(imagePath))
            {
                yield return request.SendWebRequest();

                if (request.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogError("Failed to load image: " + imagePath +
                                   " Error: " + request.error);
                    continue;
                }

                byte[] imageData = request.downloadHandler.data;

                Texture2D texture = new Texture2D(
                    2,
                    2,
                    TextureFormat.RGBA32,
                    false  // Disable mipmaps
                );

                if (!texture.LoadImage(imageData))
                {
                    Debug.LogError("Failed to load image: " + imagePath);
                    Destroy(texture);
                    continue;
                }

                Location location = new Location();

                location.fileName = fileName;
                location.panorama = texture;

                location.streetViewValues =
                    stringToStreetViewValues(location.fileName);

               

                string[] pathSections = file.Split("\\");
                string countryName = pathSections[pathSections.Length - 2];

                Country locationCountry = new Country();
                bool countryInList = false;
                foreach (Country country in countries)
                {
                    if (country.folderName == countryName)
                    {
                        locationCountry = country;
                        countryInList = true;
                        break;
                    }
                }
                if (!countryInList)
                {
                    Debug.Log("Following country was not in list: " + countryName);
                }
                locationCountry.locations.Add(location);
            }
        }

        foreach (Country country in countries)
        {
            foreach (Location location1 in country.locations)
            {
                foreach (Location location2 in country.locations)
                {
                    if (location1.fileName == location2.fileName)
                    {
                        continue;
                    }

                    Vector2 offset = getDistanceVector(location1.streetViewValues.latitude, location1.streetViewValues.longitude,
                                                       location2.streetViewValues.latitude, location2.streetViewValues.longitude);

                    location1.connections.Add(new Connection(location2, offset));
                }
            }
        }

        countries.RemoveAll(country => country.locations.Count == 0);

        //loadLocation(locations[startLocation]);
        //loadUnvisitedCountry();
        loadStartMenu();
    }

    

    void resetGame()
    {
        if (quizLength > countries.Count)
        {
            quizLength = countries.Count;
        }

        quizCountries.Clear();

        List<Country> countryPool = new List<Country>(countries);
        for (int i = 0; i < quizLength; i++)
        {
            int countryIndex = UnityEngine.Random.Range(0, countryPool.Count);
            Country countryToAdd = countryPool[countryIndex];
            quizCountries.Add(countryToAdd);

            countryPool.Remove(countryToAdd);
        }

        correctAnswers = 0;
    }

    void loadEndMenu()
    {
        foreach (GameObject ring in rings)
        {
            Destroy(ring);
        }
        rings.Clear();

        float tableHeight = 2 * buttonSpacing;
        topBox.transform.position = table.transform.position + new Vector3(0, tableHeight / 2, 0);
        restartButton.transform.position = topBox.transform.position - new Vector3(0, buttonSpacing, 0);

        continueButton.SetActive(false);

        foreach (GameObject countryButton in countryButtons)
        {
            Destroy(countryButton);
        }
        countryButtons.Clear();

        string endText = correctAnswers + "/" + quizLength + " arvattu oikein";
        if (correctAnswers == quizLength)
        {
            endText += ". Hienoa!";
        }

        topBox.SetActive(true);
        topBox.GetComponentInChildren<TMP_Text>().text = endText;

        restartButton.SetActive(true);
        restartButton.GetComponentInChildren<Interaction>().interactFunction = startButtonInteract;

        setSkybox(menuPanorama);
    }

    void startButtonInteract(GameObject startButtonBox)
    {
        startButton.SetActive(false);
        restartButton.SetActive(false);
        resetGame();
        loadUnvisitedCountry();
    }

    void loadUnvisitedCountry()
    {
        if (quizCountries.Count <= 0)
        {
            loadEndMenu();
            return;
        }

        state.currentCountry = quizCountries[0];
        quizCountries.Remove(state.currentCountry);
        loadLocation(state.currentCountry.locations[0]);

        //clear stuff
        continueButton.SetActive(false);

        foreach (GameObject countryButton in countryButtons)
        {
            Destroy(countryButton);
        }
        countryButtons.Clear();

        //create stuff
        if (optionCount > countries.Count)
        {
            optionCount = countries.Count;
        }

        topBox.GetComponentInChildren<TMP_Text>().text = "Missä maassa olet?";

        float tableHeight = (1 + optionCount) * buttonSpacing;
        topBox.transform.position = table.transform.position + new Vector3(0, tableHeight / 2, 0);

        List<Country> potentialCountries = new List<Country>(countries);
        potentialCountries.Remove(state.currentCountry);

        for (int i = 0; i < optionCount; i++)
        {
            GameObject countryButton = Instantiate(countryButtonObject);
            countryButtons.Add(countryButton);
            countryButton.transform.position = topBox.transform.position - new Vector3(0, buttonSpacing * (i + 1), 0);
             
            int countryIndex = UnityEngine.Random.Range(0, potentialCountries.Count);
            Country chosenCountry = potentialCountries[countryIndex];
            setCountryButtonCountry(countryButton, chosenCountry);
            potentialCountries.Remove(chosenCountry);

            countryButton.GetComponentInChildren<Interaction>().interactFunction = countryButtonInteract;
        }

        int correctButtonIndex = UnityEngine.Random.Range(0, optionCount);
        GameObject correctButton = countryButtons[correctButtonIndex];
        setCountryButtonCountry(correctButton, state.currentCountry);
    }

    void setCountryButtonCountry(GameObject countryButton, Country country)
    {
        countryButton.GetComponent<CountryButton>().country = country;

        Material flagMaterial = new Material(Shader.Find("Unlit/Transparent"));
        flagMaterial.mainTexture = country.flagTexture;

        GameObject flag = countryButton.GetComponent<CountryButton>().flag;
        flag.GetComponent<MeshRenderer>().material = flagMaterial;

        countryButton.GetComponentInChildren<TMP_Text>().text = country.displayName;
    }

    void countryButtonInteract(GameObject countryButtonBox)
    {
        GameObject countryButton = countryButtonBox.transform.parent.gameObject;
        Country chosenCountry = countryButton.GetComponent<CountryButton>().country;

        if (chosenCountry == state.currentCountry)
        {
            correctAnswers++;

            float tableHeight = buttonSpacing * 3;

            topBox.GetComponentInChildren<TMP_Text>().text = "Oikein!";
            topBox.transform.position = table.transform.position + new Vector3(0, tableHeight / 2, 0);

            foreach (GameObject countryButtonIter in countryButtons)
            {
                if (countryButtonIter != countryButton)
                {
                    Destroy(countryButtonIter);
                }
            }

            countryButton.transform.position = topBox.transform.position - new Vector3(0, 1 * buttonSpacing, 0);
            Destroy(countryButton.GetComponentInChildren<Interaction>());
            countryButton.GetComponent<CountryButton>().correct.SetActive(true);

            continueButton.SetActive(true);
            continueButton.transform.position = topBox.transform.position - new Vector3(0, 2 * buttonSpacing, 0);
            continueButton.GetComponentInChildren<Interaction>().interactFunction = continueButtonInteract;
        }
        else
        {
            float tableHeight = buttonSpacing * 4;

            topBox.GetComponentInChildren<TMP_Text>().text = "Oikea vastaus: " + state.currentCountry.displayName;
            topBox.transform.position = table.transform.position + new Vector3(0, tableHeight / 2, 0);

            countryButton.transform.position = topBox.transform.position - new Vector3(0, 1 * buttonSpacing, 0);
            Destroy(countryButton.GetComponentInChildren<Interaction>());
            countryButton.GetComponent<CountryButton>().wrong.SetActive(true);

            foreach (GameObject countryButtonIter in countryButtons)
            {
                if (countryButtonIter.GetComponent<CountryButton>().country == state.currentCountry)
                {
                    countryButtonIter.transform.position = topBox.transform.position - new Vector3(0, 2 * buttonSpacing, 0);
                    Destroy(countryButtonIter.GetComponentInChildren<Interaction>());
                    countryButtonIter.GetComponent<CountryButton>().correct.SetActive(true);
                }
                else
                {
                    if (countryButtonIter != countryButton)
                    {
                        Destroy(countryButtonIter);
                    }
                }
            }

            continueButton.SetActive(true);
            continueButton.transform.position = topBox.transform.position - new Vector3(0, 3 * buttonSpacing, 0);
            continueButton.GetComponentInChildren<Interaction>().interactFunction = continueButtonInteract;
        }
    }

    void handleRaycastInteraction()
    {
        Ray ray = mainCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        if (Physics.Raycast(ray, out RaycastHit hit, 100f, interactionLayer))
        {
            //Debug.Log("Hit: " + hit.collider.gameObject.name);
            GameObject hitObject = hit.collider.gameObject;

            ThingScript thingScript = hitObject.GetComponent<ThingScript>();
            if (thingScript != null)
            {
                Thing thing = thingScript.thing;

                if (thing.thingType == ThingType.BUTTON)
                {
                    thing.targetScale = expandedButtonScale;
                }

                if (thing.thingType == ThingType.RING)
                {
                    thing.targetScale = expandedRingScale;
                }
            }
        }
    }

    void continueButtonInteract(GameObject continueButtonBox)
    {
        loadUnvisitedCountry();
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        mainCamera = Camera.main;
        markerSize = buttonObject.GetComponent<Button>().correct.transform.localScale.x;
        markerExpandedSize = markerSize * 1.5f;

        StartCoroutine(LoadPanoramas());
    }

    public StreetViewValues stringToStreetViewValues(string str)
    {
        string[] pathSections = str.Split('\\');
        string fileName = pathSections[pathSections.Length - 1];
        string[] values = fileName.Split(',');

        StreetViewValues streetViewValues = new StreetViewValues();
        streetViewValues.latitude = float.Parse(values[0], CultureInfo.InvariantCulture);
        streetViewValues.longitude = float.Parse(values[1], CultureInfo.InvariantCulture);
        streetViewValues.fov = float.Parse(values[3].Replace("y", ""), CultureInfo.InvariantCulture);
        streetViewValues.heading = float.Parse(values[4].Replace("h", ""), CultureInfo.InvariantCulture);
        streetViewValues.pitch = float.Parse(values[5].Replace("t", ""), CultureInfo.InvariantCulture);

        Debug.Log(values.Length + " " + fileName);

        if (values.Length >= 7)
        {
            streetViewValues.rotation = float.Parse(values[6], CultureInfo.InvariantCulture);
        }

        return streetViewValues;
    }

    public Vector2 getDistanceVector(float lat1, float lon1, float lat2, float lon2)
    {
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

        return new Vector2(x, y) * distanceMultiplier;
    }

    public void ringInteract(GameObject ring)
    {
        loadLocation(ring.GetComponent<Ring>().targetLocation);
    }

    // Update is called once per frame
    void Update()
    {
        if (Keyboard.current != null &&
            Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            loadLocation(state.currentLocation);
        }
        if (Keyboard.current.nKey.wasPressedThisFrame)
        {
            loadUnvisitedCountry();
        }

        float rotationAmount = debugRotationSpeed * Time.deltaTime;
        if (Keyboard.current.leftShiftKey.isPressed)
        {
            rotationAmount *= 3;
        }

        if (Keyboard.current.aKey.isPressed)
        {
            player.transform.Rotate(0, -rotationAmount, 0);
        }
        if (Keyboard.current.dKey.isPressed)
        {
            player.transform.Rotate(0, rotationAmount, 0);
        }
        if (Keyboard.current.wKey.isPressed)
        {
            mainCamera.transform.Rotate(-rotationAmount, 0, 0);
        }
        if (Keyboard.current.sKey.isPressed)
        {
            mainCamera.transform.Rotate(rotationAmount, 0, 0);
        }

        handleRaycastInteraction();
        updateThings();

        if (state.exposureInAnimation)
        {
            if (state.exposureDarkening)
            {
                state.exposure = Mathf.Max(state.exposure - Time.deltaTime * exposureSpeed, 0);
                if (state.exposure == 0)
                {
                    state.exposureDarkening = false;
                    loadLocation(state.currentCountry.locations[0]);
                }
            }
            else
            {
                state.exposure = Mathf.Min(state.exposure + Time.deltaTime * exposureSpeed, 1);
                if (state.exposure == 1)
                {
                    state.exposureInAnimation = false;
                }
            }
            skyboxMaterial.SetFloat("_Exposure", state.exposure);
        }
        
    }

    public void loadLocation(Location location)
    {
        state.currentLocation = location;

        setSkybox(location.panorama);

        foreach (GameObject ring in rings)
        {
            Destroy(ring);
        }
        rings.Clear();

        foreach (Connection connection in location.connections)
        {
            GameObject ring = Instantiate(ringObject);
            ring.GetComponent<Ring>().interactor = interactor;

            Vector2 rotatedOffset = RotateVector2(connection.offset, -location.streetViewValues.rotation);
            rotatedOffset = RotateVector2(rotatedOffset, rotationAngle);
            ring.transform.position = new Vector3(rotatedOffset.x, ringHeight, rotatedOffset.y);

            lookAwayFrom(ring.transform, player.transform);
            ring.GetComponent<Interaction>().interactFunction = ringInteract;
            ring.GetComponent<Ring>().targetLocation = connection.location;
            rings.Add(ring);
        }
    }

    public void lookAwayFrom(Transform modifiable, Transform target)
    {
        Vector3 vector = target.position - modifiable.position;
        modifiable.LookAt(modifiable.position - vector);
    }

    public Vector2 RotateVector2(Vector2 vector, float angleDegrees)
    {
        float angle = angleDegrees * Mathf.Deg2Rad;

        float cos = Mathf.Cos(angle);
        float sin = Mathf.Sin(angle);

        return new Vector2(
            vector.x * cos - vector.y * sin,
            vector.x * sin + vector.y * cos
        );
    }

    public void setSkybox(Texture2D panorama)
    {
        state.currentPanorama = panorama;   
        skyboxMaterial.SetTexture("_MainTex", panorama);
        RenderSettings.skybox = skyboxMaterial;

        // Update reflections
        DynamicGI.UpdateEnvironment();
    }

    Thing createButton(int pos, ButtonType buttonType)
    {
        Thing thing = new Thing();
        thing.thingType = ThingType.BUTTON;
        thing.hasScaling = true;
        thing.inAnimation = true;
        thing.rotationOffset = 180;
        thing.targetRotationOffset = 0;
        thing.buttonPos = pos;
        thing.buttonType = buttonType;
        things.Add(thing);

        thing.gameObject = Instantiate(buttonObject);
        thing.gameObject.GetComponentInChildren<ThingScript>().thing = thing;
        thing.gameObject.GetComponentInChildren<Interaction>().interactFunction = thingInteraction;

        Button buttonScript = thing.gameObject.GetComponent<Button>();

        foreach (GameObject gameObject in buttonScript.countryButtonObjects)
        {
            gameObject.SetActive(buttonType == ButtonType.COUNTRY);
        }

        foreach (GameObject gameObject in buttonScript.textButtonObjects)
        {
            gameObject.SetActive(buttonType != ButtonType.COUNTRY);
        }

        if (buttonType == ButtonType.TEXT)
        {
            buttonScript.hitbox.SetActive(false);
        }

        return thing;
    }

    Thing createCountryButton(int pos, Country country)
    {
        Thing thing = createButton(pos, ButtonType.COUNTRY);
        thing.country = country;

        Button buttonScript = thing.gameObject.GetComponent<Button>();

        Material flagMaterial = new Material(Shader.Find("Unlit/Transparent"));
        flagMaterial.mainTexture = country.flagTexture;

        GameObject flag = buttonScript.flag;
        flag.GetComponent<MeshRenderer>().material = flagMaterial;

        buttonScript.countryText.text = country.displayName;

        return thing;
    }

    Thing createTextButton(int pos, string text)
    {
        Thing thing = createButton(pos, ButtonType.TEXT);
        setButtonText(thing, text);
        return thing;
    }

    void setButtonText(Thing thing, string text)
    {
        thing.gameObject.GetComponentInChildren<TMP_Text>().text = text;
    }

    void flipButtonAway(Thing button)
    {
        button.inAnimation = true;
        button.targetRotationOffset = -180;
        button.deleteAtRotationEnd = true;
    }

    void flipAllButtonsAway()
    {
        foreach (Thing thing in things)
        {
            if (thing.thingType == ThingType.BUTTON)
            {
                flipButtonAway(thing);
            }
        }
    }

    void thingInteraction(GameObject gameObject)
    {
        Thing interactedThing = gameObject.GetComponent<ThingScript>().thing;
        if (interactedThing.buttonType == ButtonType.START)
        {
            resetGame();

            flipAllButtonsAway();

            state.exposureInAnimation = true;
            state.exposureDarkening = true;

            state.currentCountry = quizCountries[0];
            quizCountries.Remove(state.currentCountry);

            createTextButton(0, "Missä maassa olet?");

            List<Country> optionCountries = getOptionCountries(state.currentCountry);
            for (int i = 0; i < optionCountries.Count; i++)
            {
                createCountryButton(i + 1, optionCountries[i]);
            }
        }
    }

    List<Country> getOptionCountries(Country correctCountry)
    {
        List<Country> optionCountries = new List<Country>();

        List<Country> potentialOptionCountries = new List<Country>(countries);
        potentialOptionCountries.Remove(state.currentCountry);

        int listLength = Mathf.Min(optionCount, potentialOptionCountries.Count);

        for (int i = 0; i < listLength; i++)
        {
            int countryIndex = UnityEngine.Random.Range(0, potentialOptionCountries.Count);
            Country chosenCountry = potentialOptionCountries[countryIndex];
            potentialOptionCountries.Remove(chosenCountry);

            optionCountries.Add(chosenCountry);
        }

        int correctCountryIndex = UnityEngine.Random.Range(0, listLength);
        optionCountries[correctCountryIndex] = correctCountry;

        return optionCountries;
    }

    void loadStartMenu()
    {
        setSkybox(menuPanorama);

        //float tableHeight = 2 * buttonSpacing;
        //topBox.transform.position = table.transform.position + new Vector3(0, tableHeight / 2, 0);
        //startButton.transform.position = topBox.transform.position - new Vector3(0, buttonSpacing, 0);

        //topBox.SetActive(true);
        //topBox.GetComponentInChildren<TMP_Text>().text = "Matkalippu";

        //startButton.SetActive(true);
        //startButton.GetComponentInChildren<Interaction>().interactFunction = startButtonInteract;

        Thing button1 = createButton(0, ButtonType.TEXT);
        setButtonText(button1, "Matkalippu");

        Thing button2 = createButton(1, ButtonType.START);
        setButtonText(button2, "Aloita");
    }

    public void deleteThing(Thing thing)
    {
        Destroy(thing.gameObject);
        thing.delete = true;
    }

    public void updateThings()
    {
        foreach (Thing thing in things)
        {
            if (thing.thingType == ThingType.BUTTON)
            {
                Button buttonScript = thing.gameObject.GetComponent<Button>();

                Vector3 topButtonPos = table.transform.position + new Vector3(0, state.buttonCount * buttonSpacing / 2, 0);

                thing.gameObject.transform.position = topButtonPos - new Vector3(0, thing.buttonPos * buttonSpacing, 0);


                lookAwayFrom(thing.gameObject.transform, mainCamera.transform);

                if (thing.inAnimation)
                {
                    if (Mathf.Abs(thing.rotationOffset - thing.targetRotationOffset) <= rotationSnapBound)
                    {
                        thing.rotationOffset = thing.targetRotationOffset;
                        thing.inAnimation = false;

                        if (thing.deleteAtRotationEnd)
                        {
                            deleteThing(thing);
                        }
                    }

                    thing.rotationOffset = Mathf.Lerp(thing.rotationOffset, thing.targetRotationOffset, Time.deltaTime * rotationSpeed);

                    foreach (GameObject objectToRotate in buttonScript.objectsToRotate)
                    {
                        objectToRotate.transform.localEulerAngles = new Vector3(thing.rotationOffset, 0, 0);
                    }

                    if (Mathf.Abs(thing.rotationOffset) > 90)
                    {
                        thing.gameObject.SetActive(false);
                    }
                    else
                    {
                        thing.gameObject.SetActive(true);
                    }
                }

                
            }

            if (thing.hasScaling)
            {
                GameObject objectToScale = null;

                if (thing.thingType == ThingType.RING)
                {
                    objectToScale = thing.gameObject;
                }

                if (thing.thingType == ThingType.BUTTON)
                {
                    objectToScale = thing.gameObject.GetComponent<Button>().buttonVisual;
                }

                objectToScale.transform.localScale = Vector3.Lerp(objectToScale.transform.localScale,
                    Vector3.one * thing.targetScale, expansionSpeed * Time.deltaTime);

                thing.targetScale = 1;
            }
        }

        things.RemoveAll(thing => thing.delete == true);
    }
}
