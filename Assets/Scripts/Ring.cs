using UnityEngine;

public class Ring : MonoBehaviour
{
    Camera mainCamera;
    public int targetLocationIndex;
    public Location targetLocation;

    float normalScale;
    float expandedScale;

    public float expansionSpeed = 5f;
    public float interactionRadius;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        normalScale = transform.localScale.x;
        expandedScale = normalScale * 1.5f;

        mainCamera = Camera.main;
    }

    void Update()
    {
        Vector3 direction = (transform.position - mainCamera.transform.position).normalized;

        float angle = Vector3.Angle(mainCamera.transform.forward, direction);

        float cameraDistance = Vector3.Distance(transform.position, mainCamera.transform.position);

        float interactionAngle = Mathf.Atan2(interactionRadius, cameraDistance) * Mathf.Rad2Deg;

        float targetScale = angle < interactionAngle ? expandedScale : normalScale;

        transform.localScale = Vector3.Lerp(
            transform.localScale,
            Vector3.one * targetScale,
            Time.deltaTime * expansionSpeed
        );
    }
}
