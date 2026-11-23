using UnityEngine;

/// <summary>
/// List of item combinations (GDD: "combining two items into one weapon").
/// Create in Unity: right-click in Project > Create > Marginalia > Recipe Book.
/// Add entries like: itemA = "mirror", itemB = "uvlantern", result = FocusedBeam asset.
/// Order of A and B doesn't matter. Assign the book to the Inventory component.
/// </summary>
[CreateAssetMenu(fileName = "RecipeBook", menuName = "Marginalia/Recipe Book")]
public class RecipeBook : ScriptableObject
{
    [System.Serializable]
    public class Recipe
    {
        public string itemA;
        public string itemB;
        public ItemData result;
    }

    public Recipe[] recipes;
}
