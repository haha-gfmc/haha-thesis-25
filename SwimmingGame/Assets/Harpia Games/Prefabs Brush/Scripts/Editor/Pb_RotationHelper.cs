using UnityEngine;

namespace Harpia.PrefabBrush
{
    /// <summary>
    ///     This class is used as a helper to rotate prefabs in the Prefab Brush tool.
    /// </summary>
    public static class PbRotationHelper
    {
        private static RotationTypeElement RotationField => PrefabBrush.instance.rotationField;
        private static bool AlignToHitNormalToggle => PrefabBrush.instance.toggleAlignToHit.value;
        private static bool AlignToHitNormalX => PrefabBrush.instance._alignToHitAxisX.value;
        private static bool AlignToHitNormalY => PrefabBrush.instance._alignToHitAxisY.value;
        private static bool AlignToHitNormalZ => PrefabBrush.instance._alignToHitAxisZ.value;
        private static RaycastHit LastHit => PrefabBrush.instance.lastHitInfo;
        private static Vector3 HitNormal => LastHit.normal;
        private static Camera SceneCamera => PrefabBrush.instance.sceneCamera;
        private static Transform LookAtTransform => (Transform)PrefabBrush.instance.rotationField.lookAtReferenceTransform.value;
        private static Vector3 LookAtFix => PrefabBrush.instance.rotationField.lookAtForwardFix.value;

        /// <summary>
        /// </summary>
        /// <param name="tempGo"></param>
        /// <param name="shortcutRotation">The rotation added by the use using shortcuts</param>
        /// <param name="rotationType"></param>
        /// <param name="canGenerateRandomValue"></param>
        /// <param name="freeRotation"></param>
        /// <returns></returns>
        public static Quaternion GetFinalRot(GameObject tempGo, Vector3 shortcutRotation, Quaternion freeRotation, PrefabBrush.RotationTypes rotationType, bool canGenerateRandomValue, Vector3 customPropRotation)
        {
            Quaternion originalRot = tempGo.transform.rotation;
            tempGo.transform.rotation = Quaternion.identity;
            Quaternion returnValue = Quaternion.identity;

            //Align to hit
            if (AlignToHitNormalToggle)
            {
                Vector3 normal = HitNormal;
                if (!AlignToHitNormalX) normal.x = 0;
                if (!AlignToHitNormalY) normal.y = 0;
                if (!AlignToHitNormalZ) normal.z = 0;

                Quaternion hitUp = Quaternion.FromToRotation(Vector3.up, normal.normalized);
                returnValue *= hitUp;
            }

            switch (rotationType)
            {
                case PrefabBrush.RotationTypes.Fixed:
                    returnValue *= Quaternion.Euler(RotationField.GetValue(false));
                    break;

                case PrefabBrush.RotationTypes.Random:
                    returnValue *= Quaternion.Euler(RotationField.GetValue(canGenerateRandomValue));
                    break;

                case PrefabBrush.RotationTypes.Scene_Camera_Rotation:
                    if (SceneCamera != null)
                    {
                        Vector3 cameraForward = SceneCamera.transform.forward;
                        Quaternion forwardQuaternion = Quaternion.LookRotation(cameraForward, Vector3.up);
                        returnValue *= forwardQuaternion;
                    }
                    else
                    {
                        Debug.LogError("PB_RotationHelper: Scene Camera is null!");
                    }

                    break;

                case PrefabBrush.RotationTypes.Look_At_Object:
                    if (LookAtTransform != null)
                    {
                        Vector3 direction = LookAtTransform.position - tempGo.transform.position;
                        if (direction.sqrMagnitude > 0.001f)
                        {
                            Quaternion lookRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
                            returnValue *= lookRotation;
                            returnValue *= Quaternion.Euler(LookAtFix);
                        }
                    }

                    break;
            }

            //Shortcut rotation
            returnValue *= Quaternion.Euler(shortcutRotation);

            //Free rotation
            returnValue *= freeRotation;

            //Custom prop rotation
            returnValue *= Quaternion.Euler(customPropRotation);

            tempGo.transform.rotation = originalRot;

            return returnValue;
        }

        public static Quaternion GetRandomRotation()
        {
            if (RotationField == null) return Quaternion.identity;
            if (RotationField.GetMode() == PrefabBrush.RotationTypes.Random) return Quaternion.Euler(RotationField.GetValue(true));

            return Quaternion.identity;
        }
    }
}