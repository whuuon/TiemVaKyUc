using UnityEngine;

namespace MemoryShop.Presentation
{
    /// <summary>Gives Display 1 a render pass underneath the screen-space overlay UI.</summary>
    public static class GameDisplay
    {
        public static Camera EnsureCamera()
        {
            foreach(var existing in Camera.allCameras)
                if(existing.enabled && existing.gameObject.activeInHierarchy && existing.targetDisplay==0 && existing.targetTexture==null)
                    return existing;
            var go=new GameObject("Main Camera",typeof(Camera));
            go.tag="MainCamera";go.transform.position=new Vector3(0,0,-10);
            var camera=go.GetComponent<Camera>();
            camera.orthographic=true;camera.orthographicSize=5;
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=new Color(.12f,.10f,.08f,1);
            camera.cullingMask=0;camera.depth=-100;camera.targetDisplay=0;
            camera.allowHDR=false;camera.allowMSAA=false;
            return camera;
        }
    }
}
