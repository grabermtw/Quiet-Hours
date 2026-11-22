using UnityEngine;

public class Floatier : MonoBehaviour
{
    public float amplitude = 0.25f;

    public float frequency = 2f;

    private Vector3 startLocalPosition;

    void Start()
    {
        // Store the initial local position so the object hovers relative to its placement
        startLocalPosition = transform.localPosition;
    }

    void Update()
    {
        // new vertical offset
        float yOffset = Mathf.Sin(Time.time * frequency) * amplitude;

        transform.localPosition = startLocalPosition + new Vector3(0f, yOffset, 0f);
    }
}
