using CardboardCrew.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CardboardCrew.Tests.EditMode
{
    public class AudioCatalogTests
    {
        const string CatalogPath = "Assets/Game/Data/Audio/AudioCatalog.asset";

        [Test]
        public void Catalog_MapsSpecFiles()
        {
            var c = AssetDatabase.LoadAssetAtPath<AudioCatalog>(CatalogPath);
            Assert.IsNotNull(c, "AudioCatalog.asset missing");
            Assert.AreEqual(4, c.VoicesFor("Char_4").Length);
            Assert.AreEqual("Giọng Enemy_3_5", c.VoicesFor("Enemy_5")[0].name);
            Assert.AreEqual("sfx_bom nổ", c.ClipsFor(AudioEvent.BombExplode)[0].name);
            Assert.AreEqual("Voice_Player", c.VoicesFor("char_1")[0].name);
            Assert.AreEqual(2, c.VoicesFor("Char_2").Length);
            Assert.AreEqual(1, c.VoicesFor("Char_3").Length);
            Assert.AreEqual(4, c.VoicesFor("Char_5").Length);
            Assert.AreEqual("Giọng Enemy_2 Enemy_4", c.VoicesFor("Enemy_2")[0].name);
            Assert.AreEqual("Giọng Enemy_2 Enemy_4", c.VoicesFor("Enemy_4")[0].name);
            Assert.AreEqual("Giọng Enemy_3_5", c.VoicesFor("Enemy_3")[0].name);
            Assert.AreEqual("Giọng Mad King", c.VoicesFor("Mad_King")[0].name);
            Assert.AreEqual("fx_Quái bị choáng", c.ClipsFor(AudioEvent.MonsterStunned)[0].name);
            Assert.AreEqual("Enemy dính bẫy kẹp", c.ClipsFor(AudioEvent.TrapClampHit)[0].name);
            Assert.AreEqual("sfx_bẫy đóng", c.ClipsFor(AudioEvent.TrapClampClose)[0].name);
            Assert.AreEqual("fx_thắng", c.ClipsFor(AudioEvent.Win)[0].name);
            Assert.AreEqual("fx_thua", c.ClipsFor(AudioEvent.Lose)[0].name);
            Assert.AreEqual(0, c.ClipsFor(AudioEvent.TimeWarning).Length);
            Assert.AreEqual(0, c.VoicesFor("Nobody").Length);
        }

        [Test]
        public void Catalog_HasBothMusicTracks()
        {
            var c = AssetDatabase.LoadAssetAtPath<AudioCatalog>(CatalogPath);
            Assert.IsNotNull(c, "AudioCatalog.asset missing");
            Assert.AreEqual(1, c.ClipsFor(AudioEvent.MusicMenu).Length);
            Assert.AreEqual(1, c.ClipsFor(AudioEvent.MusicLevel).Length);
            Assert.AreEqual("music_menu", c.ClipsFor(AudioEvent.MusicMenu)[0].name);
            Assert.AreEqual("music_level", c.ClipsFor(AudioEvent.MusicLevel)[0].name);
        }

        [Test]
        public void AudioImport_IsVorbisMono()
        {
            var guids = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio" });
            Assert.GreaterOrEqual(guids.Length, 21);
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = (AudioImporter)AssetImporter.GetAtPath(path);
                Assert.IsTrue(imp.forceToMono, path);
                Assert.AreEqual(AudioCompressionFormat.Vorbis, imp.defaultSampleSettings.compressionFormat, path);
                Assert.AreEqual(0.5f, imp.defaultSampleSettings.quality, 0.01f, path);
                Assert.AreEqual(AudioClipLoadType.CompressedInMemory, imp.defaultSampleSettings.loadType, path);
            }
        }
    }
}
