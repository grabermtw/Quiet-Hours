using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

public class WhiteboardControl : MonoBehaviour
{
    public Sprite[] images; 
    private DecalProjector decalProjector;

    void Awake()
    {
        decalProjector = GetComponentInChildren<DecalProjector>();
    }

    void Start()
    {
        if (images.Length > 0 && decalProjector != null)
        {
            // Launch the Coroutine immediately, but do the work next frame
            StartCoroutine(AssignDecalMaterialDelayed());
        }
    }

    private IEnumerator AssignDecalMaterialDelayed()
    {
        // Yield execution for exactly one frame. 
        // This lets HDRP fully initialize the default decal in its rendering buffer first.
        yield return null;

        Sprite randomSprite = images[Random.Range(0, images.Length)];

        if (randomSprite != null)
        {
            // Create the new material and assign the texture after HDRP is ready
            Material uniqueMaterial = new Material(decalProjector.material);
            uniqueMaterial.SetTexture("_BaseColorMap", randomSprite.texture);
            
            // Assigning the material now guarantees HDRP registers the new texture
            decalProjector.material = uniqueMaterial;
        }
    }
}