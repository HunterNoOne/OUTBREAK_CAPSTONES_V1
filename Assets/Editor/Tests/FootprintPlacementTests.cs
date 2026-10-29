using NUnit.Framework;
using OUTBREAK.Game;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OUTBREAK.Editor.Tests
{
    public sealed class FootprintPlacementTests
    {
        [Test]
        public void FootprintsFollowGroundAndRejectAirAndLowerFloors()
        {
            Scene scene = EditorSceneManager.NewPreviewScene();
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            SceneManager.MoveGameObjectToScene(floor, scene);
            floor.transform.localScale = new Vector3(10f, 0.2f, 10f);
            try
            {
                Physics.SyncTransforms();
                PhysicsScene physics = scene.GetPhysicsScene();
                Assert.IsTrue(FootprintPlacement.TryProject(physics, new Vector3(0f, 0.14f, 0f), 0.15f, out RaycastHit flat));
                Assert.AreEqual(0.1f, flat.point.y, 0.01f);
                Assert.Less(Vector3.Angle(flat.normal, Vector3.up), 0.1f);
                Assert.IsFalse(FootprintPlacement.TryProject(physics, new Vector3(0f, 1.1f, 0f), 0.2f, out _), "A jumping player must not stamp the floor below.");
                Assert.IsFalse(FootprintPlacement.TryProject(physics, new Vector3(0f, 4f, 0f), 0.2f, out _), "A missing floor must not project onto another storey.");
                floor.transform.rotation = Quaternion.Euler(0f, 0f, 25f);
                Physics.SyncTransforms();
                Vector3 surface = floor.transform.TransformPoint(new Vector3(0f, 0.5f, 0f));
                Assert.IsTrue(FootprintPlacement.TryProject(physics, surface + Vector3.up * 0.04f, 0.15f, out RaycastHit slope));
                Assert.AreEqual(25f, Vector3.Angle(slope.normal, Vector3.up), 0.1f);
                Assert.Less(Vector3.Distance(surface, slope.point), 0.01f);
                floor.transform.rotation = Quaternion.identity;
                floor.transform.position = Vector3.up * 1.2f;
                Physics.SyncTransforms();
                Assert.IsTrue(FootprintPlacement.TryProject(physics, new Vector3(0f, 1.35f, 0f), 0.15f, out RaycastHit step));
                Assert.AreEqual(1.3f, step.point.y, 0.01f);
            }
            finally { Object.DestroyImmediate(floor); EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
