using TMPro;
using UnityEngine;

public class Ring : MonoBehaviour
{
    string debugText = "";
    public TextMeshPro textObject;
    public bool test;


    public GameObject interactor;
    public Location targetLocation;

    float normalScale;
    float expandedScale;

    public float expansionSpeed;
    public float interactionRadius;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        normalScale = transform.localScale.x;
        expandedScale = normalScale * 1.5f;
    }

    void Update()
    {
        float cameraDistance = Vector3.Distance(transform.position, interactor.transform.position);
        float interactionAngle = Mathf.Atan2(interactionRadius, cameraDistance) * Mathf.Rad2Deg;

        Vector3 direction = (transform.position - interactor.transform.position).normalized;
        float angle = Vector3.Angle(interactor.transform.forward, direction);

        float targetScale = angle < interactionAngle ? expandedScale : normalScale;

        transform.localScale = Vector3.Lerp(
            transform.localScale,
            Vector3.one * targetScale,
            expansionSpeed
        );

        textObject.text =
        "Angle: " + angle.ToString("F2") +
        "\nmainCamera.transform.rotation: " + interactor.transform.rotation.ToString("F2") +
        "\ntest: " + test.ToString() +
        "\ncamera null: " + (interactor == null).ToString();
    }



    void OnGUI()
    {
        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = 24;
        style.normal.textColor = Color.black;

        Rect rect = new Rect(20, 20, 500, 150);

        GUIStyle outlineStyle = new GUIStyle(style);
        outlineStyle.normal.textColor = Color.white;

        // White outline
        GUI.Label(new Rect(rect.x - 1, rect.y, rect.width, rect.height), debugText, outlineStyle);
        GUI.Label(new Rect(rect.x + 1, rect.y, rect.width, rect.height), debugText, outlineStyle);
        GUI.Label(new Rect(rect.x, rect.y - 1, rect.width, rect.height), debugText, outlineStyle);
        GUI.Label(new Rect(rect.x, rect.y + 1, rect.width, rect.height), debugText, outlineStyle);

        // Main black text
        GUI.Label(rect, debugText, style);
    }
}


