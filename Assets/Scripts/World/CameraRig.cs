using UnityEngine;

namespace Hamaabada
{
    /// Menu drift around the lab, or an orbit around the device on the current bench. Smoothly damped.
    public class CameraRig : MonoBehaviour
    {
        public bool menu = true;
        public Vector3 target = new(0, .95f, .9f);
        public float yaw = -18, pitch = 22, dist = .85f;
        public float minDist = .18f, maxDist = 1.6f;
        Vector3 curTarget; float cYaw, cPitch, cDist;
        float menuT;
        public static CameraRig I;
        Camera cam;

        void Awake() { I = this; cam = GetComponent<Camera>(); curTarget = target; cYaw = yaw; cPitch = pitch; cDist = dist; }

        public void Focus(Vector3 t, float d, bool snap = false)
        {
            menu = false; target = t; dist = Mathf.Clamp(d, minDist, maxDist);
            if (snap) { curTarget = target; cDist = dist; cYaw = yaw; cPitch = pitch; }
        }

        public void Orbit(Vector2 delta)
        {
            yaw = Mathf.Clamp(yaw + delta.x * .25f, -125, 125);
            pitch = Mathf.Clamp(pitch - delta.y * .2f, -8, 82);
        }

        public void Zoom(float amount) { dist = Mathf.Clamp(dist * (1 - amount), minDist, maxDist); }

        void LateUpdate()
        {
            float k = 1 - Mathf.Exp(-Time.unscaledDeltaTime * 9);
            if (menu)
            {
                menuT += Time.unscaledDeltaTime * .05f;
                var p = new Vector3(-1.15f + Mathf.Sin(menuT) * .25f, 1.5f + Mathf.Sin(menuT * .7f) * .05f, -1.45f + Mathf.Cos(menuT) * .1f);
                transform.position = Vector3.Lerp(transform.position, p, k * .3f);
                var look = Quaternion.LookRotation(new Vector3(.25f, .92f, .9f) - transform.position);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, k * .3f);
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 52, k);
                return;
            }
            curTarget = Vector3.Lerp(curTarget, target, k);
            cYaw = Mathf.LerpAngle(cYaw, yaw, k); cPitch = Mathf.Lerp(cPitch, pitch, k); cDist = Mathf.Lerp(cDist, dist, k);
            var rot = Quaternion.Euler(cPitch, cYaw, 0);
            var pos = curTarget + rot * new Vector3(0, 0, -cDist);
            // keep the camera above the bench top and in front of the pegboard
            pos.y = Mathf.Max(pos.y, .8f);
            transform.position = pos;
            transform.rotation = Quaternion.LookRotation(curTarget - pos);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 45, k);
        }
    }
}
