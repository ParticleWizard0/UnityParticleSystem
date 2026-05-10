using System.Runtime.CompilerServices;
using UnityEngine;

public class MovingThing : MonoBehaviour
{

    public float speed = 5f;

    // Update is called once per frame
    void Update()
    {
        transform.Translate(Vector3.forward * speed *  Time.deltaTime);
    }
}
