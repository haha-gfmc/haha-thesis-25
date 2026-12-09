using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class Cuddle2_1Light : MonoBehaviour
{
    public Light directionalLight;
    public Light spotlight;
    public List<Color> colorList; // List of colors for the nightclub effect
    public float lightPulseInterval = 2f; // Interval for light sine wave
    //public float fogPulseInterval = 3f; // Interval for fog sine wave
    public float lightChangeInterval = 1f; // Interval for changing light color
    //public float fogChangeInterval = 1f; // Interval for changing fog color
    //public Color fogOffColor = Color.black;
    public Color lightOffColor = Color.black;


    private Color currentLightColor;
    private Color currentFogColor;
    private float lightPulseTimer = 0f;
    //private float fogPulseTimer = 0f;
    private float lightChangeTimer = 0f;
    private float fogChangeTimer = 0f;

    public Volume volume;
    private DepthOfField depthOfField;

    public float minFocalLength=0f;
    public float maxFocalLength=0f;
    public float depthOfFieldPulsePeriod=5f;
    private float depthOfFieldTimer=0f;
    private float initialFocalLength;

    private Vignette vignette;
    public float minVignetteIntensity;
    public float maxVignetteIntensity;
    private float initialVignetteIntensity;

    public MeshRenderer background;
    private Material material;
    public float backgroundColorLerpValue=1f;

    void Start()
    {
        if (directionalLight != null)
        {
            currentLightColor = directionalLight.color;
        }
        currentFogColor = RenderSettings.fogColor;

        volume.sharedProfile.TryGet<DepthOfField>(out depthOfField);
        initialFocalLength=depthOfField.focalLength.value;
        volume.sharedProfile.TryGet<Vignette>(out vignette);
        initialVignetteIntensity=vignette.intensity.value;
        
    }

    void Update()
    {
        //Update light pulse
        lightPulseTimer += Time.deltaTime;
        float lightFrequency = (Mathf.PI * 2) / lightPulseInterval; // Frequency based on interval
        float lightIntensity = Mathf.Sin(lightPulseTimer * lightFrequency) * 0.5f + 0.5f; // Sine wave between 0 and 1
        if (directionalLight != null)
        {
            directionalLight.color = Color.Lerp(lightOffColor, currentLightColor, lightIntensity);
        }
        if (spotlight != null)
        {
            spotlight.color = Color.Lerp(lightOffColor, currentLightColor, lightIntensity);
        }

        // Change light color at intervals
        lightChangeTimer += Time.deltaTime;
        if (lightChangeTimer >= lightChangeInterval)
        {
            lightChangeTimer = 0f;
            currentLightColor = GetRandomColor(currentLightColor);
        }

        background.material.SetColor("_Emission",Color.Lerp(background.material.GetColor("_Emission"),currentLightColor,Time.deltaTime*backgroundColorLerpValue));

        //change depth of field
        depthOfFieldTimer+=Time.deltaTime;
        depthOfField.focalLength.value=minFocalLength+(maxFocalLength-minFocalLength)*(1+Mathf.Sin(depthOfFieldTimer*Mathf.PI*2f/depthOfFieldPulsePeriod))/2f;
        vignette.intensity.value=minVignetteIntensity+(maxVignetteIntensity-minVignetteIntensity)*(1+Mathf.Sin(depthOfFieldTimer*Mathf.PI*2f/depthOfFieldPulsePeriod))/2f;
    

        // Update fog pulse
        /*
        fogPulseTimer += Time.deltaTime;
        float fogFrequency = (Mathf.PI * 2) / fogPulseInterval; // Frequency based on interval
        float fogIntensity = Mathf.Sin(fogPulseTimer * fogFrequency) * 0.5f + 0.5f; // Sine wave between 0 and 1
        RenderSettings.fogColor = Color.Lerp(fogOffColor, currentFogColor, fogIntensity);
        

        // Change fog color at intervals
        fogChangeTimer += Time.deltaTime;
        if (fogChangeTimer >= fogChangeInterval)
        {
            fogChangeTimer = 0f;
            currentFogColor = GetRandomColor(currentFogColor);
        }
        */
    }

    private Color GetRandomColor(Color excludeColor)
    {
        if (colorList == null || colorList.Count == 0)
        {
            return excludeColor; // Return the same color if the list is empty
        }

        Color newColor = colorList[Random.Range(0, colorList.Count)];
        if (newColor == excludeColor)
        {
            newColor = colorList[Random.Range(0, colorList.Count)];
        }

        return newColor;
    }

    void OnDestroy()
    {
        depthOfField.focalLength.value=initialFocalLength;
        vignette.intensity.value=initialVignetteIntensity;
    }
}
