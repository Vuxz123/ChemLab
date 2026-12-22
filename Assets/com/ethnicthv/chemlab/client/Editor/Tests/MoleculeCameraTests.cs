using com.ethnicthv.chemlab.client.ui.compound;
using NUnit.Framework;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.tests
{
    public class MoleculeCameraTests
    {
        private Transform _box;
        private Camera _camera;

        [SetUp]
        public void SetUp()
        {
            _box = new GameObject("CameraBox").transform;
            _camera = new GameObject("Camera").AddComponent<Camera>();
            _camera.transform.SetParent(_box);
            _camera.transform.localPosition = new Vector3(0, 0, -20);
            _camera.fieldOfView = 34;
            _camera.nearClipPlane = 3;
            _camera.farClipPlane = 100;
            _camera.aspect = 16f / 9;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_box.gameObject);
        }

        private float Distance => -_camera.transform.localPosition.z;

        [Test]
        public void Frame_SmallMolecule_KeepsTheUsualDistance()
        {
            MoleculeCamera.Frame(_box, (new Vector3(1, 1, 1), new Vector3(3, 5, 1)));

            Assert.AreEqual(new Vector3(2, 3, 1), _box.position);
            Assert.AreEqual(20, Distance, 0.001f);
        }

        [TestCase(6, 13, 0, 1.78f)]
        [TestCase(6, 13, 0, 0.5f)]
        [TestCase(60, 4, 4, 1.78f)]
        [TestCase(150, 40, 40, 1.78f)]
        public void Frame_LargeMolecule_IsWhollyVisibleFromEverySide(float x, float y, float z, float aspect)
        {
            _camera.aspect = aspect;
            var size = new Vector3(x, y, z);
            MoleculeCamera.Frame(_box, (Vector3.zero, size));

            foreach (var turn in new[] { Vector3.zero, new(0, 90, 0), new(90, 0, 0), new(0, 0, 90), new(35, 50, 20) })
            {
                _box.rotation = Quaternion.Euler(turn);
                for (var i = 0; i < 8; i++)
                {
                    var corner = Vector3.Scale(size, new Vector3(i & 1, (i >> 1) & 1, i >> 2));
                    var point = _camera.WorldToViewportPoint(corner);
                    Assert.That(point.x, Is.InRange(0f, 1f), turn + " " + corner);
                    Assert.That(point.y, Is.InRange(0f, 1f), turn + " " + corner);
                    Assert.That(point.z, Is.InRange(_camera.nearClipPlane, _camera.farClipPlane), turn + " " + corner);
                }
            }
        }

        [Test]
        public void Frame_SmallMoleculeAfterALargeOne_ComesBackCloser()
        {
            MoleculeCamera.Frame(_box, (Vector3.zero, Vector3.one * 30));
            MoleculeCamera.Frame(_box, (Vector3.zero, Vector3.one));

            Assert.AreEqual(20, Distance, 0.001f);
        }

        [Test]
        public void Zoom_StartsFromTheCurrentDistance()
        {
            MoleculeCamera.Frame(_box, (Vector3.zero, Vector3.one * 30));
            var distance = Distance;

            MoleculeCamera.Zoom(_camera, 2);

            Assert.AreEqual(distance - 2, Distance, 0.001f);
        }

        [Test]
        public void Zoom_StopsBeforeTheMoleculeAndTheEndOfTheView()
        {
            MoleculeCamera.Zoom(_camera, 1000);
            Assert.Greater(Distance, _camera.nearClipPlane);

            MoleculeCamera.Zoom(_camera, -1000);
            Assert.Less(Distance, _camera.farClipPlane);
        }
    }
}
