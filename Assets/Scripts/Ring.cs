using UnityEditor.Rendering;
using UnityEngine;

public class Ring : Interactive
{
    public Camera targetCamera;
    public int targetLocationIndex;
    public GameObject executor;

    void LateUpdate()
    {
        if (targetCamera == null)
            targetCamera = Camera.main;

        transform.LookAt(
            transform.position + targetCamera.transform.rotation * Vector3.forward,
            targetCamera.transform.rotation * Vector3.up
        );
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    public float normalScale = 1f;
    public float expandedScale = 1.5f;
    public float speed = 5f;
    public float viewAngle = 15f;

    void Update()
    {
        if (targetCamera == null)
            targetCamera = Camera.main;

        Vector3 direction = (transform.position - targetCamera.transform.position).normalized;

        float angle = Vector3.Angle(targetCamera.transform.forward, direction);

        float targetScale = angle < viewAngle
            ? expandedScale
            : normalScale;

        transform.localScale = Vector3.Lerp(
            transform.localScale,
            Vector3.one * targetScale,
            Time.deltaTime * speed
        );
    }

    public new void Interact()
    {
        executor.GetComponent<Main>().switchLocation(targetLocationIndex);
    }
}
