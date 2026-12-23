using com.ethnicthv.chemlab.engine.molecule;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.api.core
{
    public interface ISolidDisplayManager
    {
        (Sprite Sprite, Color Color) GetSolidDisplay(Molecule solid);
    }
}