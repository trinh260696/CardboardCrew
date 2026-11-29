using System.IO;
using System.Linq;
using CardboardCrew.EditorTools;
using NUnit.Framework;
using UnityEditor;

namespace CardboardCrew.Tests.EditMode
{
    public class SpineWebTextureTests
    {
        [Test]
        public void SpinePngs_HaveWebOverride()
        {
            var paths = SpineWebTextureImport.SpinePngPaths().ToList();
            Assert.Greater(paths.Count, 0);
            var missing = paths.Where(p => !SpineWebTextureImport.HasWebOverride((TextureImporter)AssetImporter.GetAtPath(p))).ToList();
            Assert.IsEmpty(missing, "no WebGL override: " + string.Join(", ", missing));
        }

        /// Spine computes region UVs from the page size written in the atlas text; if a page had no size line
        /// it would fall back to the (now smaller) imported texture size and the regions would break.
        [Test]
        public void SpineAtlases_DeclarePageSize()
        {
            var atlases = Directory.GetFiles(SpineWebTextureImport.Root, "*.atlas.txt", SearchOption.AllDirectories);
            Assert.Greater(atlases.Length, 0);
            foreach (var atlas in atlases)
            {
                var lines = File.ReadAllLines(atlas).Select(l => l.TrimEnd()).ToList(); // region fields are indented, page fields are not
                int pages = lines.Count(l => l.EndsWith(".png"));
                int sizes = lines.Count(l => l.StartsWith("size:") && !l.StartsWith("size: 0"));
                Assert.Greater(pages, 0, atlas);
                Assert.GreaterOrEqual(sizes, pages, "page without size line in " + atlas);
            }
        }
    }
}
