using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.engine.molecule;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.room
{
    /// <summary>
    /// Fills the cabinets with jars of the common substances, and hands out jars of all others.
    /// </summary>
    public class SubstanceStore : MonoBehaviour
    {
        [SerializeField] private GameObject jarPrefab;
        [Tooltip("The places for the common substances")]
        [SerializeField] private Transform[] spots;
        [Tooltip("The places in the storeroom for the other substances")]
        [SerializeField] private Transform[] storeSpots;
        [Tooltip("Where a jar that was asked for is put")]
        [SerializeField] private Shelf[] counters;

        public int SpotCount => spots.Length;
        public int StoreSpotCount => storeSpots.Length;

        private void Start()
        {
            var substances = GetSubstances();
            for (var i = 0; i < SubstanceCatalog.CommonCount; i++) CreateJar(substances[i], spots[i], false);
            var others = substances.Skip(SubstanceCatalog.CommonCount).Zip(storeSpots, (substance, spot) => (substance, spot));
            foreach (var (substance, spot) in others) CreateJar(substance, spot, false);
        }

        //Note: substances can be added while the game runs
        public List<Substance> GetSubstances()
        {
            return SubstanceCatalog.GetAll(Translator.Instance, Molecule.GetAllMolecules());
        }

        /// <summary>
        /// Put a jar with this substance on the counter.
        /// </summary>
        /// <returns>Whether there was room for it</returns>
        public bool TryHandOut(Substance substance)
        {
            //Note: away from everything, until its place is known
            var jar = CreateJar(substance, new Pose(Vector3.down * 1000, Quaternion.identity), true);
            var box = jar.GetComponent<BoxCollider>();
            foreach (var counter in counters)
            {
                if (counter.TryPlace(jar.GetMainTransform(), box)) return true;
            }

            Destroy(jar.GetMainTransform().gameObject);
            return false;
        }

        //Note: the label is at the front of the spot
        private SubstanceJar CreateJar(Substance substance, Transform spot, bool isExtra)
        {
            return CreateJar(substance, new Pose(spot.position, spot.rotation), isExtra);
        }

        private SubstanceJar CreateJar(Substance substance, Pose place, bool isExtra)
        {
            var jar = Instantiate(jarPrefab, place.position, place.rotation, transform).GetComponentInChildren<SubstanceJar>();
            jar.Setup(substance, isExtra);
            return jar;
        }
    }
}
