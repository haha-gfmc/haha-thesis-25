using UnityEngine;

public class RotatingThing : MonoBehaviour
{
    public Vector3 rotationIntensity;
    //private Vector3 originalRotation;

    //public bool matchMusic=false;

    //public bool randomOffset=false;
    // void Start()
    // {
    //     originalRotation=transform.rotation.eulerAngles;
    // }

    void Update()
    {
        // float period=rotationPeriod;
        // if(matchMusic){
        //     period=60f*period/MusicBeat.GetBPM();
        // }
        // rotationTimer+=Time.deltaTime;

        transform.Rotate(rotationIntensity*Time.deltaTime);
    }

}
