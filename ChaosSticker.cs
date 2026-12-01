using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace CloverPit.Polish
{
    internal sealed class ChaosSticker
    {
        private const string Name = "Chaos sticker [pl]";
        private readonly Texture2D texture;
        private GameObject instance;
        private Mesh mesh;
        private Material material;
        private int sceneHandle = -1;

        private ChaosSticker(Texture2D texture)
        {
            this.texture = texture;
        }

        internal static ChaosSticker Load()
        {
            string path = Path.Combine(Application.dataPath, "CloverPit-PL-chaos.png");
            if (!File.Exists(path))
                return null;

            Texture2D image = null;
            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                if (bytes.Length < 24 || bytes.Length > 65536 || bytes[0] != 137 || bytes[1] != 80 ||
                    bytes[2] != 78 || bytes[3] != 71 || bytes[16] != 0 || bytes[17] != 0 ||
                    bytes[18] != 0 || bytes[19] != 64 || bytes[20] != 0 || bytes[21] != 0 ||
                    bytes[22] != 0 || bytes[23] != 51)
                    throw new InvalidDataException("Expected a 64 × 51 Chaos PNG.");

                image = new Texture2D(64, 51, TextureFormat.RGBA32, true);
                if (!ImageConversion.LoadImage(image, bytes))
                    throw new InvalidDataException("Could not decode the Chaos PNG.");
                image.name = "CloverPit PL Chaos";
                image.filterMode = FilterMode.Point;
                image.wrapMode = TextureWrapMode.Clamp;
                return new ChaosSticker(image);
            }
            catch (Exception error)
            {
                if (image)
                    Object.Destroy(image);
                Debug.LogWarning("[CloverPit Polish] Chaos artwork could not be loaded: " + error.Message);
                return null;
            }
        }

        internal void Apply()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (sceneHandle == scene.handle)
                return;
            Restore();
            sceneHandle = scene.handle;
            if (scene.buildIndex != 2)
                return;

            GameObject room = scene.GetRootGameObjects().FirstOrDefault(root => root.name == "Room");
            if (!room)
                return;
            var reference = room.GetComponentsInChildren<MeshRenderer>(true)
                .FirstOrDefault(prop => prop.name == "Mesh__RaccoinQuad");
            if (!reference || !reference.sharedMaterial || !reference.sharedMaterial.mainTexture ||
                reference.sharedMaterial.mainTexture.name != "Texture_Raccoin")
                return;

            try
            {
                const float width = .74f;
                const float half = width / 2;
                float height = width * texture.height / texture.width;
                instance = new GameObject(Name) { layer = reference.gameObject.layer };
                instance.transform.SetParent(room.transform, false);
                instance.transform.localPosition = new Vector3(1.98f, 5.03f, 6.947f);

                mesh = new Mesh { name = Name };
                mesh.vertices = new[] { new Vector3(-half, 0, 0), new Vector3(half, 0, 0),
                    new Vector3(half, height, 0), new Vector3(-half, height, 0) };
                mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
                mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
                mesh.colors32 = Enumerable.Repeat(new Color32(255, 255, 255, 255), 4).ToArray();
                mesh.RecalculateNormals();
                instance.AddComponent<MeshFilter>().sharedMesh = mesh;
                material = new Material(reference.sharedMaterial) { name = Name, mainTexture = texture,
                    mainTextureScale = Vector2.one, mainTextureOffset = Vector2.zero };
                var renderer = instance.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            catch (Exception error)
            {
                Restore();
                sceneHandle = scene.handle;
                Debug.LogWarning("[CloverPit Polish] Chaos artwork could not be applied: " + error.Message);
            }
        }

        internal void Restore()
        {
            if (instance)
            {
                instance.SetActive(false);
                Object.Destroy(instance);
            }
            if (mesh)
                Object.Destroy(mesh);
            if (material)
                Object.Destroy(material);
            instance = null;
            mesh = null;
            material = null;
            sceneHandle = -1;
        }

        internal void Release()
        {
            Restore();
            Object.Destroy(texture);
        }
    }
}
