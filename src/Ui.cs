using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Markup;

namespace DishGuide
{
    // Only the language preference is stored. All windows use the same selection.
    internal static class Ui
    {
        internal static bool Sinhala {get; private set;}
        static readonly string Settings=Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DishGuide","language.txt");
        static readonly Dictionary<string,string[]> Labels=new Dictionary<string,string[]> {
            {"MainTitle",new[]{"DishGuide  •  Satellite alignment","DishGuide  •  චන්ද්‍රිකා ඇන්ටෙනාව සකසන්න"}},
            {"Television",new[]{"Dialog TV  ·  Sri Lanka","ඩයලොග් ටීවී  ·  ශ්‍රී ලංකාව"}},
            {"GuideButton",new[]{"Aiming guide","උපදෙස්"}},
            {"CopyButton",new[]{"Copy settings","පිටපත් කරන්න"}},
            {"Site",new[]{"Dish location","ඩිෂ් එක ඇති තැන"}},
            {"SiteNote",new[]{"Enter coordinates or drop a pin.","ඛණ්ඩාංක ඇතුළත් කරන්න."}},
            {"LatName",new[]{"Latitude","අක්ෂාංශය"}},
            {"LonName",new[]{"Longitude","දේශාංශය"}},
            {"LatHint",new[]{"Latitude in degrees north","උතුරු අක්ෂාංශය අංශකවලින්"}},
            {"LonHint",new[]{"Longitude in degrees east","නැගෙනහිර දේශාංශය අංශකවලින්"}},
            {"ClearButton",new[]{"Clear","මකන්න"}},
            {"MapButton",new[]{"Choose on map","සිතියමෙන් තෝරන්න"}},
            {"AzimuthTitle",new[]{"Azimuth","දිශා කෝණය"}},
            {"Horizontal",new[]{"Horizontal compass bearing","මාලිමාවෙන් මනින තිරස් කෝණය"}},
            {"MagneticNorth",new[]{"Magnetic north","චුම්බක උතුර"}},
            {"ElevationTitle",new[]{"Elevation","උන්නති කෝණය"}},
            {"ElevationNote",new[]{"Angle above the horizon","ක්ෂිතිජයට ඉහළින් ඇති කෝණය"}},
            {"LnbTitle",new[]{"LNB rotation","LNB භ්‍රමණය"}},
            {"ViewingSide",new[]{"LNB viewing side","LNB එක බලන පැත්ත"}},
            {"FrontOption",new[]{"Front","ඉදිරිපස"}},
            {"RearOption",new[]{"Rear","පිටුපස"}},
            {"Face",new[]{"Facing the dish","ඩිෂ් එකට මුහුණලා"}},
            {"Behind",new[]{"Behind the dish","ඩිෂ් එක පිටුපස සිට"}},
            {"PlayButton",new[]{"Show rotation","කරකවන ආකාරය බලන්න"}},
            {"MapWindow",new[]{"Choose dish location  ·  DishGuide","ඩිෂ් එක ඇති තැන තෝරන්න  ·  DishGuide"}},
            {"MapHeader",new[]{"Set the dish location","ඩිෂ් එක ඇති තැන තෝරන්න"}},
            {"MapIntro",new[]{"Drag to pan, scroll to zoom and click to drop a pin. The gold line points toward the satellite.","සිතියම ඇදගෙන ගොස් මවුස් රෝදයෙන් විශාල කරන්න. ඩිෂ් එක ඇති තැන ක්ලික් කරන්න. රන් පැහැති රේඛාවෙන් චන්ද්‍රිකාව ඇති දිශාව පෙන්වයි."}},
            {"MapAccess",new[]{"OpenStreetMap. Arrow keys to pan, plus or minus to zoom, space to select the center.","OpenStreetMap. සිතියම ගෙන යාමට ඊතල යතුරුත් විශාලනයට + හෝ − යතුරුත් භාවිත කරන්න. මැද ලක්ෂ්‍යය තේරීමට හිස්තැන් යතුර ඔබන්න."}},
            {"ZoomIn",new[]{"Zoom in","විශාල කරන්න"}},
            {"ZoomOut",new[]{"Zoom out","කුඩා කරන්න"}},
            {"MapHome",new[]{"Fit Sri Lanka","ශ්‍රී ලංකාවම පෙන්වන්න"}},
            {"Loading",new[]{"Loading map…","සිතියම විවෘත වෙමින් පවතී…"}},
            {"RetryButton",new[]{"Retry","නැවත උත්සාහ කරන්න"}},
            {"CancelButton",new[]{"Cancel","අවලංගු කරන්න"}},
            {"UseButton",new[]{"Use this pin","මෙම ස්ථානය තෝරන්න"}},
            {"GuideWindow",new[]{"Aiming guide  ·  DishGuide","ඇන්ටෙනාව සැකසීම  ·  DishGuide"}},
            {"GuideHeader",new[]{"Aiming your dish","ඩිෂ් ඇන්ටෙනාව සකසන ආකාරය"}},
            {"DoneButton",new[]{"Done","වසන්න"}},
            {"GuideOne",new[]{"1   Set the dish location","1   ඩිෂ් එක ඇති තැන තෝරන්න"}},
            {"GuideOneText",new[]{"Choose on map opens OpenStreetMap. Zoom in, click your dish and select Use this pin. You can also paste a latitude and longitude pair into Latitude.","“සිතියමෙන් තෝරන්න” ඔබා සිතියම විශාල කරන්න. ඩිෂ් එක ඇති තැන ක්ලික් කර “මෙම ස්ථානය තෝරන්න” ඔබන්න. අක්ෂාංශය සහ දේශාංශය එකවර පිටපත් කර අක්ෂාංශ කොටුවට ඇලවීමටත් පුළුවන."}},
            {"GuideTwo",new[]{"2   Find the compass bearing","2   මාලිමාවෙන් දිශාව සොයන්න"}},
            {"GuideTwoText",new[]{"Stand behind the dish facing the direction it points. Keep your phone away from metal. Set your compass to magnetic north and aim for the displayed azimuth.","ඩිෂ් එක පිටුපස සිට එය යොමු වී ඇති දිශාව බලන්න. දුරකථනය ලෝහවලින් ඈත් කර තබන්න. මාලිමාව චුම්බක උතුරට සකසා තිරයේ පෙන්වන දිශා කෝණයට ඩිෂ් එක හරවන්න."}},
            {"GuideThree",new[]{"3   Set the elevation","3   උන්නති කෝණය සකසන්න"}},
            {"GuideThreeText",new[]{"Use the bracket scale. The face of an offset dish can look lower than the signal path.","ආධාරකයේ ඇති අංශක පරිමාණය භාවිත කරන්න. ඕෆ්සෙට් ඩිෂ් එකක මුහුණත සංඥාව එන දිශාවට වඩා පහළට යොමු වී ඇති සේ පෙනිය හැකිය."}},
            {"GuideFour",new[]{"4   Rotate the LNB","4   LNB එක කරකවන්න"}},
            {"GuideFourText",new[]{"Mark the current position of the cylindrical receiver. Select Front when facing the dish or Rear when looking toward the satellite. Follow the gold pointer from the LNB’s zero mark and keep the feed depth unchanged.","මුලින්ම LNB එකේ දැනට ඇති පිහිටීම සලකුණු කරන්න. ඩිෂ් එකට මුහුණලා සිටී නම් “ඉදිරිපස” ද, ඩිෂ් එක පිටුපස සිට චන්ද්‍රිකාව දෙස බලන්නේ නම් “පිටුපස” ද තෝරන්න. LNB එක ඉදිරියට හෝ පසුපසට නොකර 0° සලකුණේ සිට රන් පැහැති ඊතලය අනුව කරකවන්න."}},
            {"Tune",new[]{"Make small adjustments, pausing to check signal quality on the decoder. Confirm a Dialog TV channel before tightening.","ටිකෙන් ටික සකසමින් වරින් වර ඩිකෝඩරයේ සංඥා ගුණාත්මකභාවය බලන්න. ඇණ තද කිරීමට පෙර ඩයලොග් ටීවී නාලිකාවක් පෙනෙන බව තහවුරු කරන්න."}},
            {"Safety",new[]{"Use an installer for roof work. Stay clear of power lines and avoid storms.","වහලේ වැඩ සඳහා කාර්මිකයෙකුගේ සහාය ලබාගන්න. විදුලි රැහැන්වලින් ඈත් වන්න. අයහපත් කාලගුණයේදී වැඩ නොකරන්න."}},
            {"PasteHint",new[]{"Paste both coordinates together as latitude, longitude.","අක්ෂාංශය සහ දේශාංශය කොමාවකින් වෙන් කර එකවර අලවන්න."}},
            {"Copied",new[]{"Copied","පිටපත් කළා"}},
            {"CopyRetry",new[]{"Retry copy","නැවත පිටපත් කරන්න"}},
            {"Pasted",new[]{"Coordinate pair pasted. Check the dish pin with Choose on map.","ඛණ්ඩාංක ඇතුළත් කළා. “සිතියමෙන් තෝරන්න” ඔබා ස්ථානය පරීක්ෂා කරන්න."}},
            {"WrongPair",new[]{"Check the pasted coordinates. Use latitude first, then longitude in decimal degrees.","ඛණ්ඩාංක පරීක්ෂා කරන්න. මුලින් අක්ෂාංශයත් පසුව දේශාංශයත් දශම අංශකවලින් ඇතුළත් කරන්න."}},
            {"StartHint",new[]{"Pick your dish on the map or paste both coordinates into Latitude.","සිතියමෙන් ස්ථානය තෝරන්න හෝ ඛණ්ඩාංක දෙකම අක්ෂාංශ කොටුවට අලවන්න."}},
            {"BadSite",new[]{"Enter both coordinates within Sri Lanka (5.8–10.1° N, 79.4–82.1° E).","ශ්‍රී ලංකාව තුළ ස්ථානයක ඛණ්ඩාංක ඇතුළත් කරන්න (5.8–10.1° N, 79.4–82.1° E)."}},
            {"Zero",new[]{"Rotate from the 0° mark","0° සලකුණේ සිට කරකවන්න"}},
            {"CW",new[]{"Clockwise","දක්ෂිණාවර්තව"}},
            {"CCW",new[]{"Counterclockwise","වාමාවර්තව"}},
            {"RotationFormat",new[]{"{0} from 0°","0° සිට {0}"}},
            {"ReadyHint",new[]{"Use magnetic north on your compass. Fine-tune for peak signal quality.","මාලිමාව චුම්බක උතුරට සකසන්න. හොඳම සංඥාව ලැබෙන තෙක් ටිකෙන් ටික සකසන්න."}},
            {"ExpiredHint",new[]{"Magnetic bearing unavailable. Check the date or update the magnetic model.","දිශා කෝණය ලබාගත නොහැක. දිනය පරීක්ෂා කරන්න හෝ චුම්බක ආකෘතිය යාවත්කාලීන කරන්න."}},
            {"DateWarning",new[]{"Check date or update WMM2025","දිනය හෝ WMM2025 පරීක්ෂා කරන්න"}},
            {"Unavailable",new[]{"Unavailable","ලබාගත නොහැක"}},
            {"ChoosePoint",new[]{"Set location","ස්ථානය"}},
            {"ForBearing",new[]{"to see bearing","තෝරන්න"}},
            {"Bearing",new[]{"BEARING","දිශාව"}},
            {"Horizon",new[]{"Horizon","ක්ෂිතිජය"}},
            {"PathLabel",new[]{"Signal path","සංඥා මඟ"}},
            {"OutOfRange",new[]{"Pick a point within Sri Lanka.","ශ්‍රී ලංකාව තුළ ස්ථානයක් තෝරන්න."}},
            {"ZoomHint",new[]{"   ·   Use + to refine","   ·   විශාල කිරීමට + ඔබන්න"}},
            {"NoPin",new[]{"Zoom in and click the dish location.","සිතියම විශාල කර ඩිෂ් එක ඇති තැන ක්ලික් කරන්න."}},
            {"Level",new[]{"Zoom ","විශාලනය "}},
            {"MapError",new[]{"Some map tiles are unavailable. Check your connection.","සිතියමේ කොටස් නොපෙනේ. අන්තර්ජාල සබඳතාව බලන්න."}},
            {"Summary",new[]{"DishGuide  |  Dialog TV Sri Lanka\r\n{0:F7}° N, {1:F7}° E\r\nAzerspace-2 / Intelsat 38  |  45.1° E\r\nMagnetic bearing  {2}\r\nElevation  {3:F1}°\r\nLNB skew from zero  {4:F1}° {5} ({6})\r\nConfirm decoder signal quality.","DishGuide  |  ඩයලොග් ටීවී ශ්‍රී ලංකාව\r\n{0:F7}° N, {1:F7}° E\r\nAzerspace-2 / Intelsat 38  |  45.1° E\r\nචුම්බක දිශා කෝණය  {2}\r\nඋන්නති කෝණය  {3:F1}°\r\nLNB එක 0° සිට {5} {4:F1}° ({6})\r\nඩිකෝඩරයේ සංඥා ගුණාත්මකභාවය පරීක්ෂා කරන්න."}},
        };

        internal static string T(string key)
        {
            return Labels[key][Sinhala?1:0];
        }

        internal static bool SavedSinhala()
        {
            try {return File.Exists(Settings) && File.ReadAllText(Settings).Trim()=="si";}
            catch(IOException) {return false;}
            catch(UnauthorizedAccessException) {return false;}
        }

        internal static void Select(Window window,bool sinhala,bool save)
        {
            Sinhala=sinhala;
            Apply(window);
            if(!save)return;
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(Settings));
                File.WriteAllText(Settings,sinhala?"si":"en");
            }
            catch(IOException) {}
            catch(UnauthorizedAccessException) {}
        }

        internal static void Apply(Window window)
        {
            window.Language=XmlLanguage.GetLanguage(Sinhala?"si-LK":"en-US");
            var family=new FontFamily(new Uri("pack://application:,,,/DishGuide;component/fonts/"),
                Sinhala?"./#Noto Serif Sinhala":"./#Cinzel");
            window.Resources["UiFont"]=family;
            window.Resources["UiBody"]=Sinhala?family:new FontFamily("Segoe UI");
            foreach(var pair in Labels)window.Resources["Ui"+pair.Key]=T(pair.Key);
        }
    }
}
