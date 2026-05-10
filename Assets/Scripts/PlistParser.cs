// ============================================================
// PlistParser — Parse Cocos2d .plist sprite sheet definitions
// Extracts sprite frame regions from XML plist format
// ============================================================
using System.Collections.Generic;
using System.Xml;
using UnityEngine;

public static class PlistParser
{
    public static Dictionary<string, Rect> Parse(string plistPath)
    {
        var result = new Dictionary<string, Rect>();
        string xml = System.IO.File.ReadAllText(plistPath);
        var doc = new XmlDocument();
        doc.LoadXml(xml);

        // Navigate to frames dict: plist > dict > key("frames") > dict
        var rootDict = doc.SelectSingleNode("//plist/dict");
        if (rootDict == null) return result;

        var nodes = rootDict.ChildNodes;
        bool foundFrames = false;
        foreach (XmlNode node in nodes)
        {
            if (node.Name == "key" && node.InnerText == "frames")
            {
                foundFrames = true;
                continue;
            }
            if (foundFrames && node.Name == "dict")
            {
                ParseFramesDict(node, result);
                break;
            }
        }
        return result;
    }

    static void ParseFramesDict(XmlNode dictNode, Dictionary<string, Rect> result)
    {
        var children = dictNode.ChildNodes;
        string currentName = null;

        foreach (XmlNode node in children)
        {
            if (node.Name == "key")
            {
                currentName = node.InnerText;
            }
            else if (node.Name == "dict" && currentName != null)
            {
                var frameRect = ParseRectFromDict(node, "frame");
                if (frameRect.HasValue)
                    result[currentName] = frameRect.Value;
                currentName = null;
            }
        }
    }

    static Rect? ParseRectFromDict(XmlNode dictNode, string keyName)
    {
        var children = dictNode.ChildNodes;
        bool foundKey = false;

        foreach (XmlNode node in children)
        {
            if (node.Name == "key" && node.InnerText == keyName)
            {
                foundKey = true;
                continue;
            }
            if (foundKey && node.Name == "string")
            {
                return ParsePlistRect(node.InnerText);
            }
        }
        return null;
    }

    // Parse "{{x,y},{w,h}}" format (Cocos2d plist rect)
    public static Rect ParsePlistRect(string s)
    {
        s = s.Replace("{", "").Replace("}", "").Trim();
        var parts = s.Split(',');
        if (parts.Length < 4) return new Rect();

        float x = float.Parse(parts[0].Trim());
        float y = float.Parse(parts[1].Trim());
        float w = float.Parse(parts[2].Trim());
        float h = float.Parse(parts[3].Trim());

        return new Rect(x, y, w, h);
    }

    // Parse "{w,h}" format
    public static Vector2 ParsePlistSize(string s)
    {
        s = s.Replace("{", "").Replace("}", "").Trim();
        var parts = s.Split(',');
        if (parts.Length < 2) return Vector2.zero;

        float w = float.Parse(parts[0].Trim());
        float h = float.Parse(parts[1].Trim());
        return new Vector2(w, h);
    }
}
