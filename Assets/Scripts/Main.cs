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
    public float tableRotation;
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
public enum ThingType
{
    BUTTON, TIMER, RING
}

[System.Serializable]
public enum ButtonType
{
    TEXT, START, COUNTRY, NEXT, CREDITS, QUIT
}

[System.Serializable]
public enum TimerType
{
    SECOND_MARKER, CORRECT_ANSWER_RESULTS, WRONG_ANSWER_RESULTS, SHOW_COUNTRY_BUTTONS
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
    public bool inRotation = false;
    public bool markerInAnimation = false;
    public int buttonPos = 0;
    public ButtonType buttonType = ButtonType.TEXT;
    public bool deleteAtRotationEnd = false;
    public bool delete = false;
    public Country country = null;
    public TimerType timerType;
    public float timer = 0;
    public Location targetLocation = null;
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
    public Thing correctOption;
    public Thing chosenOption;
    public int correctAnswers = 0;
    public float tableRotation = -80;
    public float tableTargetRotation = -80;
}

public class Main : MonoBehaviour
{
    //Initialize stuff
    public TextMeshPro debugText;
    public string debugCountryDisplayName;

    public LayerMask interactionLayer;
    public GameObject interactor;
    public Material skyboxMaterial;
    public GameObject ringObject;
    public GameObject player;
    public GameObject table;
    public GameObject buttonObject;
    public Texture2D menuPanorama;
    public Material darkestButtonMaterial;
    public Material darkerButtonMaterial;

     
    public List<Country> countries = new List<Country>();
    public List<Country> quizCountries = new List<Country>();
    public List<Thing> things = new List<Thing>();

    public State state = new State();


    public float debugRotationSpeed;
    public float ringHeight;
    public float rotationAngle;
    public float distanceMultiplier;
    public int optionCount;
    public float buttonSpacing;
    public int quizLength;
    public float expandedButtonScale;
    public float expandedRingScale;
    public float expansionSpeed;
    public float rotationSpeed;
    public float tableRotationSpeed;
    public float exposureSpeed;
    public float rotationSnapBound;
    public float scalingSnapBound;
    public float markerSize;
    public float markerAnimationSpeed;
    public float markerAnimationDelay;
    public float countryButtonShowDelay;
    public float raycastRange;

    Camera mainCamera;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        mainCamera = Camera.main;
        skyboxMaterial.SetFloat("_Rotation", 0);
        skyboxMaterial.SetFloat("_Exposure", 1);
        StartCoroutine(LoadPanoramas());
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
            goToNextCountry();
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

                    if (state.currentCountry == null || state.currentCountry.locations.Count == 0)
                    {
                        deleteRings();
                        setSkybox(menuPanorama);
                        skyboxMaterial.SetFloat("_Rotation", 0);
                    }
                    else
                    {
                        loadLocation(state.currentCountry.locations[0]);
                    }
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

        floatApproach(ref state.tableRotation, state.tableTargetRotation, tableRotationSpeed, 0);
        updateTablePosition();
    }

    void updateTablePosition()
    {
        Vector2 pos = new Vector2(table.transform.position.x, table.transform.position.z);
        pos = setVector2Angle(pos, state.tableRotation);
        table.transform.position = new Vector3(pos.x, table.transform.position.y, pos.y);
    }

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

        state.correctAnswers = 0;
    }

    void loadEndMenu()
    {
        startCountryTransition(null);

        flipAllButtonsAway();

        string endText = state.correctAnswers + "/" + quizLength + " maata oikein";
        if (state.correctAnswers == quizLength)
        {
            endText += ". Hienoa!";
        }

        createButton(0, ButtonType.TEXT, endText);
        createButton(1, ButtonType.START, "Uudelleen");
        createButton(2, ButtonType.QUIT, "Poistu");
    }

    void handleRaycastInteraction()
    {
        Ray ray = new Ray(
            interactor.transform.position,
            interactor.transform.forward
        );

        if (Physics.Raycast(ray, out RaycastHit hit, raycastRange, interactionLayer))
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

    void deleteRings()
    {
        foreach (Thing thing in things)
        {
            if (thing.thingType == ThingType.RING)
            {
                deleteThing(thing);
            }
        }
    }

    public void loadLocation(Location location)
    {
        state.currentLocation = location;

        setSkybox(location.panorama);
        skyboxMaterial.SetFloat("_Rotation", location.streetViewValues.rotation);

        deleteRings();

        foreach (Connection connection in location.connections)
        {
            Vector2 rotatedOffset = rotateVector2(connection.offset, rotationAngle);

            createRing(new Vector3(rotatedOffset.x, ringHeight, rotatedOffset.y), connection.location);
        }
    }

    public void createRing(Vector3 position, Location targetLocation)
    {
        Thing ring = new Thing();
        things.Add(ring);

        ring.thingType = ThingType.RING;
        ring.hasScaling = true;

        ring.gameObject = Instantiate(ringObject);
        ring.gameObject.transform.position = position;
        lookAwayFrom(ring.gameObject.transform, interactor.transform);

        ring.targetLocation = targetLocation;

        ring.gameObject.GetComponent<Interaction>().interactFunction = thingInteraction;
        ring.gameObject.GetComponent<ThingScript>().thing = ring;
    }

    public void lookAwayFrom(Transform modifiable, Transform target)
    {
        Vector3 vector = target.position - modifiable.position;
        modifiable.LookAt(modifiable.position - vector);
    }

    public Vector2 setVector2Angle(Vector2 vector, float angleDegrees)
    {
        float length = vector.magnitude;
        float angle = angleDegrees * Mathf.Deg2Rad;

        return new Vector2(
            Mathf.Cos(angle) * length,
            Mathf.Sin(angle) * length
        );
    }

    public Vector2 rotateVector2(Vector2 vector, float angleDegrees)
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

    Thing createButton(int pos, ButtonType buttonType, string text = "")
    {
        Thing button = new Thing();
        button.thingType = ThingType.BUTTON;
        button.hasScaling = true;
        button.inRotation = true;
        button.rotationOffset = 180;
        button.targetRotationOffset = 0;
        button.buttonPos = pos;
        button.buttonType = buttonType;
        things.Add(button);

        button.gameObject = Instantiate(buttonObject);
        button.gameObject.GetComponentInChildren<ThingScript>().thing = button;
        button.gameObject.GetComponentInChildren<Interaction>().interactFunction = thingInteraction;

        if (text != "")
        {
            setButtonText(button, text);
        }

        Button buttonScript = button.gameObject.GetComponent<Button>();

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
            disableButtonInteraction(button);
            setButtonMaterial(button, darkestButtonMaterial);
        }

        if (buttonType == ButtonType.COUNTRY)
        {
            setButtonMaterial(button, darkerButtonMaterial);
        }

        if (buttonType == ButtonType.START)
        {
            setButtonMaterial(button, darkerButtonMaterial);
        }

        return button;
    }

    void setButtonMaterial(Thing button, Material material)
    {
        Button buttonScript = button.gameObject.GetComponent<Button>();
        buttonScript.box.GetComponent<MeshRenderer>().material = material;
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

    void setButtonText(Thing thing, string text)
    {
        thing.gameObject.GetComponentInChildren<TMP_Text>().text = text;
    }

    void flipButtonAway(Thing button)
    {
        button.inRotation = true;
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

        if (interactedThing.thingType == ThingType.BUTTON)
        {
            if (interactedThing.buttonType == ButtonType.START)
            {
                resetGame();
                goToNextCountry();
            }

            if (interactedThing.buttonType == ButtonType.NEXT)
            {
                goToNextCountry();
            }

            if (interactedThing.buttonType == ButtonType.CREDITS)
            {
                flipAllButtonsAway();

                createButton(0, ButtonType.TEXT, "Tekijät");

                Thing creatorButton1 = createButton(1, ButtonType.TEXT, "Veikka Päivärinta");
                setButtonMaterial(creatorButton1, darkerButtonMaterial);

                Thing creatorButton2 = createButton(2, ButtonType.TEXT, "Helena Paakki");
                setButtonMaterial(creatorButton2, darkerButtonMaterial);

                createButton(3, ButtonType.QUIT, "Takaisin");
            }

            if (interactedThing.buttonType == ButtonType.QUIT)
            {
                loadStartMenu();
            }

            if (interactedThing.buttonType == ButtonType.COUNTRY)
            {
                disableButtonInteractions();

                state.chosenOption = interactedThing;

                if (interactedThing.country == state.currentCountry)
                {
                    state.correctAnswers++;
                    activateMarker(interactedThing, true);
                    createTimer(markerAnimationDelay, TimerType.CORRECT_ANSWER_RESULTS);
                }
                else
                {
                    activateMarker(interactedThing, false);
                    createTimer(markerAnimationDelay, TimerType.SECOND_MARKER);
                    createTimer(markerAnimationDelay * 2, TimerType.WRONG_ANSWER_RESULTS);
                }
            }
        }

        if (interactedThing.thingType == ThingType.RING)
        {
            loadLocation(interactedThing.targetLocation);
        }
    }

    void startCountryTransition(Country country)
    {
        state.exposureInAnimation = true;
        state.exposureDarkening = true;
        state.currentCountry = country;
    }

    void goToNextCountry()
    {
        if (quizCountries.Count == 0)
        {
            loadEndMenu();
            return;
        }

        startCountryTransition(quizCountries[0]);
        quizCountries.Remove(state.currentCountry);

        if (debugCountryDisplayName != "")
        {
            foreach (Country country in countries)
            {
                if (country.displayName == debugCountryDisplayName)
                {
                    startCountryTransition(country);
                }
            }
        }

        state.tableTargetRotation = getClosestNewAngle(state.tableTargetRotation, state.currentCountry.tableRotation);

        createTimer(countryButtonShowDelay, TimerType.SHOW_COUNTRY_BUTTONS);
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

        flipAllButtonsAway();

        createButton(0, ButtonType.TEXT, "° MATKALIPPU °");
        createButton(1, ButtonType.START, "Aloita");
        createButton(2, ButtonType.CREDITS, "Tekijät");
    }

    public void deleteThing(Thing thing)
    {
        Destroy(thing.gameObject);
        thing.delete = true;
    }

    public void disableButtonInteraction(Thing button)
    {
        button.gameObject.GetComponent<Button>().hitbox.SetActive(false);
    }

    public void disableButtonInteractions()
    {
        foreach (Thing thing in things)
        {
            if (thing.thingType == ThingType.BUTTON)
            {
                disableButtonInteraction(thing);
            }
        }
    }

    public void updateThings()
    {
        int thingCount = things.Count;
        for (int thingIndex = 0; thingIndex < thingCount; thingIndex++)
        {
            Thing thing = things[thingIndex];

            if (thing.delete)
            {
                continue;
            }

            if (thing.thingType == ThingType.BUTTON)
            {
                Button buttonScript = thing.gameObject.GetComponent<Button>();

                Vector3 topButtonPos = table.transform.position + new Vector3(0, state.buttonCount * buttonSpacing / 2, 0);

                thing.gameObject.transform.position = topButtonPos - new Vector3(0, thing.buttonPos * buttonSpacing, 0);


                lookAwayFrom(thing.gameObject.transform, interactor.transform);

                if (thing.inRotation)
                {
                    bool rotationDone = floatApproach(ref thing.rotationOffset, thing.targetRotationOffset, rotationSpeed, rotationSnapBound);
                    if (rotationDone)
                    {
                        thing.inRotation = false;

                        if (thing.deleteAtRotationEnd)
                        {
                            deleteThing(thing);
                        }
                    }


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

                if (thing.markerInAnimation)
                {
                    GameObject marker = buttonScript.marker;

                    Vector3 localScale = marker.transform.localScale;
                    bool scalingDone = vector3Approach(ref localScale, Vector3.one * markerSize, markerAnimationSpeed, 0);
                    marker.transform.localScale = localScale;

                    Vector3 localEulerAngles = marker.transform.localEulerAngles;
                    bool rotationDone = vector3Approach(ref localEulerAngles, Vector3.zero, markerAnimationSpeed, 0);
                    marker.transform.localEulerAngles = localEulerAngles;

                    if (scalingDone && rotationDone)
                    {
                        thing.markerInAnimation = false;
                    }
                }
            }

            if (thing.thingType == ThingType.TIMER)
            {
                thing.timer -= Time.deltaTime;
                if (thing.timer <= 0)
                {
                    thing.delete = true;

                    if (thing.timerType == TimerType.SECOND_MARKER)
                    {
                        activateMarker(state.correctOption, true);
                    }

                    if (thing.timerType == TimerType.CORRECT_ANSWER_RESULTS)
                    {
                        flipAllButtonsAway();

                        Thing topButton = createButton(0, ButtonType.TEXT, "Oikein!");

                        Thing correctCountryButton = createCountryButton(1, state.currentCountry);
                        disableButtonInteraction(correctCountryButton);
                        activateMarker(correctCountryButton, true);

                        createButton(2, ButtonType.NEXT, "Jatka");
                    }

                    if (thing.timerType == TimerType.WRONG_ANSWER_RESULTS)
                    {
                        flipAllButtonsAway();

                        Thing topButton = createButton(0, ButtonType.TEXT, "Oikea vastaus: " + state.currentCountry.displayName);

                        Thing correctCountryButton = createCountryButton(1, state.currentCountry);
                        disableButtonInteraction(correctCountryButton);
                        activateMarker(correctCountryButton, true);

                        Thing wrongCountryButton = createCountryButton(2, state.chosenOption.country);
                        disableButtonInteraction(wrongCountryButton);
                        activateMarker(wrongCountryButton, false);

                        Thing nextButton = createButton(3, ButtonType.NEXT, "Jatka");
                    }

                    if (thing.timerType == TimerType.SHOW_COUNTRY_BUTTONS)
                    {
                        flipAllButtonsAway();

                        Thing topButton = createButton(0, ButtonType.TEXT, "Missä maassa olet?");

                        List<Country> optionCountries = getOptionCountries(state.currentCountry);
                        for (int i = 0; i < optionCountries.Count; i++)
                        {
                            Thing optionThing = createCountryButton(i + 1, optionCountries[i]);
                            if (optionThing.country == state.currentCountry)
                            {
                                state.correctOption = optionThing;
                            }
                        }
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

                Vector3 localScale = objectToScale.transform.localScale;
                vector3Approach(ref localScale, Vector3.one * thing.targetScale, expansionSpeed, 0);
                objectToScale.transform.localScale = localScale;

                thing.targetScale = 1;
            }
        }

        things.RemoveAll(thing => thing.delete == true);
    }

    bool floatApproach(ref float value, float target, float speed, float snapBound)
    {
        value = Mathf.Lerp(value, target, Time.deltaTime * speed);
        if (Mathf.Abs(target - value) <= snapBound)
        {
            value = target;
            return true;
        }
        return false;
    }

    bool vector3Approach(ref Vector3 value, Vector3 target, float speed, float snapBound)
    {
        value = Vector3.Lerp(value, target, Time.deltaTime * speed);
        if (value.magnitude <= snapBound)
        {
            value = target;
            return true;
        }
        return false;
    }

    void createTimer(float seconds, TimerType timerType)
    {
        Thing thing = new Thing();
        thing.thingType = ThingType.TIMER;
        thing.timerType = timerType;
        thing.timer = seconds;
        things.Add(thing);
    }

    void activateMarker(Thing button, bool correct)
    {
        button.markerInAnimation = true;
        button.gameObject.GetComponent<Button>().marker.transform.localEulerAngles = new Vector3(0, 0, 180);
        button.gameObject.GetComponent<Button>().marker.transform.localScale = new Vector3(0, 0, 0);
        if (correct)
        {
            button.gameObject.GetComponent<Button>().correct.SetActive(true);
        }
        else
        {
            button.gameObject.GetComponent<Button>().wrong.SetActive(true);
        }
    }

    float getClosestNewAngle(float oldAngle, float newAngle)
    {
        float angleDiff = newAngle - oldAngle;
        angleDiff %= 360;

        if (angleDiff < -180)
        {
            angleDiff += 360;
        }

        if (angleDiff > 180)
        {
            angleDiff -= 360;
        }

        return oldAngle + angleDiff;
    }
}
