using UnityEngine;

namespace GameHackathon.Core
{
    public sealed partial class Adventure
    {
        private Transform prizePivot;
        private RenderTexture preview;
        private Texture2D glow;

        private void ShowPrize(bool celebrate = false)
        {
            if (celebrate) { RewardAudio.Play(gameObject, save.chapter); }
            SetControls(false);
            if (guide != null) { guide.Suppress = true; }
            clock = 0;
            var camera = new GameObject("Витрина").AddComponent<Camera>();
            camera.transform.position = new Vector3(0, -500, -5);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.orthographic = true;
            camera.orthographicSize = 1;
            camera.nearClipPlane = .1f;
            camera.farClipPlane = 10;
            camera.allowHDR = false;
            camera.cullingMask = 1 << 31;
            view.cullingMask &= ~(1 << 31);
            preview = new RenderTexture(512, 512, 24, RenderTextureFormat.ARGB32);
            camera.targetTexture = preview;

            prizePivot = new GameObject(AdventureSave.Items[save.chapter]).transform;
            prizePivot.position = camera.transform.position + Vector3.forward * 5;
            var item = Prize(save.chapter, prizePivot.position);
            foreach (var part in item.GetComponentsInChildren<Transform>()) { part.gameObject.layer = 31; }
            var renderers = item.GetComponentsInChildren<Renderer>();
            var bounds = renderers[0].bounds;
            var light = new MaterialPropertyBlock();
            light.SetColor("_AmbientColor", new Color(1.2f, 1.1f, 1f));
            light.SetColor("_EmissionColor", new Color(.075f, .042f, .009f));
            foreach (var part in renderers)
            {
                if (!part.HasPropertyBlock()) { part.SetPropertyBlock(light); }
                bounds.Encapsulate(part.bounds);
            }
            item.transform.position += prizePivot.position - bounds.center;
            item.transform.SetParent(prizePivot, true);
            prizePivot.localScale = Vector3.one * (1.65f / Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z));

            glow = new Texture2D(192, 192, TextureFormat.RGBA32, false);
            for (int y = 0; y < 192; y++)
            {
                for (int x = 0; x < 192; x++)
                {
                    float dx = (x-96)/96f, dy = (y-96)/96f;
                    float falloff = Mathf.Clamp01(1 - Mathf.Sqrt(dx*dx + dy*dy));
                    float rays = Mathf.Pow(Mathf.Abs(Mathf.Cos(8*Mathf.Atan2(dy,dx))), 12);
                    glow.SetPixel(x, y, new Color(1, .72f + .25f*falloff, .37f, falloff*(1.15f + .5f*rays)));
                }
            }
            glow.Apply(false, true);
        }

        private void AnimatePrize()
        {
            float yaw = save.chapter == 2 ? 47 : 0;
            prizePivot.rotation = Quaternion.Euler(0, yaw + 22*Mathf.Sin(clock*1.7f), 9*Mathf.Cos(clock*2));
        }

        private void PrizeUI()
        {
            float h = Screen.height;
            Vector2 center = new Vector2(Screen.width*.5f, h*.5f);
            ParkUI.Fill(new Rect(0,0,Screen.width,h), new Color(.012f,.052f,.09f,.86f));
            var matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(clock*13, center);
            float halo = h*(.87f + .035f*Mathf.Sin(clock*4));
            GUI.DrawTexture(new Rect(center.x-halo*.5f, center.y-halo*.5f, halo, halo), glow);
            GUI.matrix = matrix;
            float size = h * Mathf.SmoothStep(.08f,.51f,clock/.72f);
            GUI.DrawTexture(new Rect(center.x-size*.5f,center.y-size*.5f,size,size), preview);
            var title = ParkUI.Title;
            title.fontSize = Mathf.RoundToInt(h*.062f);
            title.normal.textColor = ParkUI.Gold;
            GUI.Label(new Rect(0,.08f*h,Screen.width,.15f*h), "Желание исполнено!", title);
            GUI.Label(new Rect(0,.734f*h,Screen.width,.08f*h), AdventureSave.Items[save.chapter], ParkUI.Title);
            if (clock > .8f) { ActionButton("Дальше"); }
        }

        private void OnDestroy()
        {
            if (guide != null) { guide.Opened -= Inspect; }
            if (trackMesh) { Destroy(trackMesh); }
            if (preview) { Destroy(preview); }
            if (glow) { Destroy(glow); }
        }
    }
}
