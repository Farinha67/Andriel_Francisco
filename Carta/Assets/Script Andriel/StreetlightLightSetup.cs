using UnityEngine;

[DisallowMultipleComponent]
public sealed class StreetlightLightSetup : MonoBehaviour
{
    [SerializeField] private Vector3 lampOffset = new Vector3(0f, 1.62f, 0.05f);
    [SerializeField, Min(1f)] private float lampRange = 12f;
    [SerializeField, Min(0f)] private float lampIntensity = 2f;
    [SerializeField] private Color lampColor = new Color(1f, 0.76f, 0.48f, 1f);

    private void Awake()
    {
        Light[] existingLights = GetComponentsInChildren<Light>(true);
        bool hasWorkingPointLight = false;

        foreach (Light existingLight in existingLights)
        {
            if (existingLight == null)
                continue;

            if (existingLight.enabled && existingLight.range <= 0f)
            {
                existingLight.range = lampRange;
                existingLight.intensity = lampIntensity;
                existingLight.color = lampColor;
                existingLight.shadows = LightShadows.None;
            }

            if (existingLight.enabled && existingLight.type == LightType.Point && existingLight.range > 0f)
                hasWorkingPointLight = true;
        }

        if (!hasWorkingPointLight)
            CriarLuzDoPoste();
    }

    private void CriarLuzDoPoste()
    {
        GameObject lightObject = new GameObject("Streetlight Glow");
        lightObject.transform.SetParent(transform, false);
        lightObject.transform.localPosition = lampOffset;
        lightObject.transform.localRotation = Quaternion.identity;

        Light lamp = lightObject.AddComponent<Light>();
        lamp.type = LightType.Point;
        lamp.color = lampColor;
        lamp.intensity = lampIntensity;
        lamp.range = lampRange;
        lamp.shadows = LightShadows.None;
        lamp.bounceIntensity = 0f;
        lamp.renderMode = LightRenderMode.Auto;
    }
}
