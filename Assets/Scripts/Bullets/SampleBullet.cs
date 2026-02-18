using R3;
using UnityEngine;

public class SampleBullet : MonoBehaviour
{
    Sliceable sliceable;
    PolygonCollider2D myCollider;
    Rigidbody2D rb;
    float initialArea;

    void Awake()
    {
        sliceable = GetComponent<Sliceable>();
        myCollider = GetComponent<PolygonCollider2D>();
        rb = GetComponent<Rigidbody2D>();

        initialArea = sliceable.GetArea();

        sliceable.Sliced.Subscribe(_ => OnSlice())
                        .AddTo(this);
    }

    void OnSlice()
    {
        if(sliceable.GetArea() * 3 < initialArea)
        {
            rb.bodyType = RigidbodyType2D.Dynamic;
            myCollider.enabled = false;
        }
    }
}
