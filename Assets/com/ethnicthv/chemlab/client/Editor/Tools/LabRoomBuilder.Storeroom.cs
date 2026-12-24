using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.game.device;
using com.ethnicthv.chemlab.client.game.room;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.editor
{
    /// <summary>
    /// The room behind the front wall, with racks for spare tools and for the less common substances.
    /// </summary>
    public static partial class LabRoomBuilder
    {
        // The inside of the storeroom
        private const float StoreLeft = -38;
        private const float StoreRight = 2;
        private const float StoreBack = -68;
        private const float StoreFront = Front - WallThickness;

        // The door between the two rooms
        private const float DoorMiddle = -20;
        private const float DoorWidth = 14;
        private const float DoorHeight = 31;
        private const float DoorThickness = 0.8f;
        private const float FrameWidth = 0.9f;

        private const float BoardThickness = 0.5f;
        private const float PostWidth = 0.6f;
        private const float JarDistance = 1.8f;

        // The tops of the boards. The player looks from a height of about 13.
        private static readonly float[] JarBoards = { -9.8f, -4, 2, 8, 14 };
        private static readonly float[] ToolBoards = { -7.5f, -0.5f, 6.5f, 13.5f };

        private static void AddFrontWall(GameObject parent)
        {
            const float left = DoorMiddle - DoorWidth / 2, right = DoorMiddle + DoorWidth / 2;
            var top = _floor + DoorHeight;
            AddPart(Left, left, _floor, Ceiling);
            AddPart(right, Right, _floor, Ceiling);
            AddPart(left, right, top, Ceiling);

            foreach (var side in new[] { left - FrameWidth / 2, right + FrameWidth / 2 })
                AddFrame(new Vector3(side, _floor + DoorHeight / 2), new Vector2(FrameWidth, DoorHeight));
            AddFrame(new Vector3(DoorMiddle, top + FrameWidth / 2), new Vector2(DoorWidth + 2 * FrameWidth, FrameWidth));

            void AddFrame(Vector2 middle, Vector2 size)
            {
                AddBox(parent, "Door Frame", "LabFront", new Vector3(middle.x, middle.y, Front + 0.1f), new Vector3(size.x, size.y, 0.2f));
            }

            void AddPart(float fromX, float toX, float fromY, float toY)
            {
                AddBox(parent, "Front Wall", "LabWall",
                    new Vector3((fromX + toX) / 2, (fromY + toY) / 2, Front - WallThickness / 2),
                    new Vector3(toX - fromX, toY - fromY, WallThickness));
            }
        }

        private static void AddStoreroom(GameObject room)
        {
            var storeroom = LabToolBuilder.AddChild(room, "Storeroom");
            AddStoreroomWalls(storeroom);
            AddStoreroomDoor(storeroom);
            AddSign(storeroom, "STOREROOM", new Vector3(DoorMiddle, _floor + DoorHeight + 3, Front + 0.1f), 180);

            const float middle = (StoreLeft + StoreRight) / 2;
            const float depth = 6;
            var jars = AddRack(storeroom, new Vector3(middle, 0, StoreBack + depth / 2), 180, new Vector2(34, depth), JarBoards);
            AddJarSpots(room.GetComponentInChildren<SubstanceStore>(), jars, 34);
            AddSign(storeroom, "MORE SUBSTANCES", new Vector3(middle, 21, StoreBack + 0.1f), 180);

            const float toolDepth = 7;
            var size = new Vector2(20, toolDepth);
            AddToolRack(storeroom, new Vector3(StoreLeft + toolDepth / 2, 0, -50.5f), -90, size);
            AddToolRack(storeroom, new Vector3(StoreRight - toolDepth / 2, 0, -50.5f), 90, size);
            AddSign(storeroom, "SPARE TOOLS", new Vector3(StoreLeft + 0.1f, 18, -50.5f), -90);
            AddSign(storeroom, "SPARE TOOLS", new Vector3(StoreRight - 0.1f, 18, -50.5f), 90);
        }

        private static void AddStoreroomWalls(GameObject parent)
        {
            const float half = WallThickness / 2;
            var (width, depth, height) = (StoreRight - StoreLeft, StoreFront - StoreBack, Ceiling - _floor);
            var middle = new Vector3((StoreLeft + StoreRight) / 2, (Ceiling + _floor) / 2, (StoreFront + StoreBack) / 2);
            //Note: the floor also lies under the door
            AddBox(parent, "Floor", "LabFloor", new Vector3(middle.x, _floor - half, (Front + StoreBack) / 2),
                new Vector3(width, WallThickness, Front - StoreBack));
            AddBox(parent, "Ceiling", "LabCeiling", new Vector3(middle.x, Ceiling + half, middle.z), new Vector3(width, WallThickness, depth));
            AddBox(parent, "Back Wall", "LabWall", new Vector3(middle.x, middle.y, StoreBack - half), new Vector3(width, height, WallThickness));
            AddBox(parent, "Left Wall", "LabWall", new Vector3(StoreLeft - half, middle.y, middle.z), new Vector3(WallThickness, height, depth));
            AddBox(parent, "Right Wall", "LabWall", new Vector3(StoreRight + half, middle.y, middle.z), new Vector3(WallThickness, height, depth));
            AddBox(parent, "Lamp", "LabLamp", new Vector3(middle.x, Ceiling - 0.2f, middle.z), new Vector3(18, 0.4f, 4));
        }

        //Note: as for all furniture, its front is at the negative z
        private static void AddStoreroomDoor(GameObject parent)
        {
            var frame = LabToolBuilder.AddChild(parent, "Storeroom Door");
            frame.transform.localPosition = new Vector3(DoorMiddle, _floor, Front - DoorThickness / 2);
            frame.transform.localRotation = Quaternion.Euler(0, 180, 0);

            var panel = LabToolBuilder.AddChild(frame, "Door");
            panel.layer = LayerMask.NameToLayer(TableLayer);
            panel.transform.localPosition = new Vector3(DoorWidth / 2, 0, 0);
            var middle = new Vector3(-DoorWidth / 2, DoorHeight / 2, 0);
            var size = new Vector3(DoorWidth - 0.1f, DoorHeight - 0.1f, DoorThickness);
            AddPiece("LabDoorWood", middle, size);
            foreach (var side in new[] { -1, 1 })
                AddPiece("LabSteel", new Vector3(1.4f - DoorWidth, 15, side * (DoorThickness / 2 + 0.3f)), new Vector3(1.6f, 0.4f, 0.6f));

            var box = panel.AddComponent<BoxCollider>();
            box.center = middle;
            box.size = size;
            var door = panel.AddComponent<Door>();
            LabToolBuilder.Set(door, "openTurn", new Vector3(0, -DoorTurn, 0));
            LabToolBuilder.Set(door, "duration", 0.6f);
            LabToolBuilder.Set(door, "stopsPlayer", true);
            AddLandmark(panel, "Storeroom");

            void AddPiece(string material, Vector3 position, Vector3 pieceSize)
            {
                var piece = LabToolBuilder.AddChild(panel, material);
                piece.transform.localPosition = position;
                piece.AddComponent<MeshFilter>().sharedMesh = CreateBox(pieceSize);
                piece.AddComponent<MeshRenderer>().sharedMaterial = LabMaterials.Get(material);
            }
        }

        /// <param name="parent"> The room </param>
        /// <param name="position"> The middle of the rack, at the height of the tables </param>
        /// <param name="angle"> Where its back is, in degrees </param>
        /// <param name="size"> The width and the depth </param>
        /// <param name="boards"> The heights of the boards </param>
        private static Transform AddRack(GameObject parent, Vector3 position, float angle, Vector2 size, IReadOnlyList<float> boards)
        {
            var rack = LabToolBuilder.AddChild(parent, "Rack");
            rack.transform.localPosition = position;
            rack.transform.localRotation = Quaternion.Euler(0, angle, 0);
            var layer = LayerMask.NameToLayer(TableLayer);
            foreach (var top in boards)
            {
                AddBox(rack, "Board", "LabWood", new Vector3(0, top - BoardThickness / 2, 0), new Vector3(size.x, BoardThickness, size.y))
                    .layer = layer;
            }

            var height = boards.Last() - _floor;
            foreach (var x in new[] { -1, 1 })
            foreach (var z in new[] { -1, 1 })
            {
                var post = new Vector3(x * (size.x + PostWidth) / 2, _floor + height / 2, z * (size.y - PostWidth) / 2);
                AddBox(rack, "Post", "LabSteel", post, new Vector3(PostWidth, height, PostWidth)).layer = layer;
            }

            return rack.transform;
        }

        private static void AddToolRack(GameObject parent, Vector3 position, float angle, Vector2 size)
        {
            var rack = AddRack(parent, position, angle, size, ToolBoards);
            for (var i = 0; i < ToolBoards.Length - 1; i++)
            {
                var room = new Vector3(size.x - 1, ToolBoards[i + 1] - ToolBoards[i] - BoardThickness, size.y - 0.5f);
                AddShelf(rack.gameObject, "Spare Shelf", rack.TransformPoint(Vector3.up * ToolBoards[i]), angle, room, true);
            }
        }

        private static void AddJarSpots(SubstanceStore store, Transform rack, float width)
        {
            var spots = LabToolBuilder.AddChild(store.gameObject, "Store Spots");
            var count = Mathf.FloorToInt((width - 1) / JarDistance);
            //Note: the names go on from the left to the right
            foreach (var top in JarBoards.Reverse())
            for (var i = 0; i < count; i++)
            {
                //Note: near the edge, so that the lower ones can be seen too
                var place = new Vector3((i - (count - 1) / 2f) * JarDistance, top, -1.8f);
                LabToolBuilder.AddChild(spots, "Spot").transform.SetPositionAndRotation(rack.TransformPoint(place), rack.rotation);
            }

            Set(store, "storeSpots", spots.transform.Cast<Transform>().ToArray());
        }
    }
}
