using TMPro;
using UnityEngine;

public class Ring : MonoBehaviour
{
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
        float distance = Vector3.Distance(transform.position, interactor.transform.position);
        float interactionAngle = Mathf.Atan2(interactionRadius, distance) * Mathf.Rad2Deg;

        Vector3 direction = (transform.position - interactor.transform.position).normalized;
        float angle = Vector3.Angle(interactor.transform.forward, direction);

        float targetScale = angle < interactionAngle ? expandedScale : normalScale;

        transform.localScale = Vector3.Lerp(
            transform.localScale,
            Vector3.one * targetScale,
            expansionSpeed * Time.deltaTime
        );
    }
}


