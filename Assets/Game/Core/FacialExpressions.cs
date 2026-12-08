using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace NpcDemo.Game
{
    /// <summary>Authored facial expressions (<c>Assets/Game/Data/facial_expressions.json</c>): named sets of blendshape
    /// weights in 0..1. Plain DTO for JsonUtility; applying it to a body is Presentation's job.</summary>
    [Serializable]
    public sealed class FacialExpressions
    {
        public const string DataPath = "Assets/Game/Data/facial_expressions.json";
        public const string Smile = "smile";

        public List<Expression> expressions = new();

        [Serializable]
        public sealed class Expression
        {
            public string name;
            public List<ShapeWeight> shapes = new();
        }

        [Serializable]
        public sealed class ShapeWeight
        {
            public string shape;
            /// <summary>0..1, where 1 is the full blendshape.</summary>
            public float weight;
        }

        /// <summary>Reads and parses the file at <paramref name="path"/> (project-relative); throws when it is missing or invalid.</summary>
        public static FacialExpressions Load(string path)
        {
            if (!File.Exists(path))
                throw new FileNotFoundException($"FacialExpressions: data file not found at {path}");
            return Parse(File.ReadAllText(path), path);
        }

        /// <summary>Parses and validates <paramref name="json"/>; <paramref name="source"/> names it in error messages.</summary>
        public static FacialExpressions Parse(string json, string source)
        {
            FacialExpressions data;
            try { data = JsonUtility.FromJson<FacialExpressions>(json); }
            catch (ArgumentException e) { throw new InvalidOperationException($"FacialExpressions: {source} is not valid JSON: {e.Message}", e); }
            if (data?.expressions == null || data.expressions.Count == 0)
                throw new InvalidOperationException($"FacialExpressions: {source} declares no expressions");
            foreach (var expression in data.expressions) Validate(expression, source);
            return data;
        }

        /// <summary>The expression called <paramref name="name"/>; throws, listing the known names, when there is none.</summary>
        public Expression Get(string name)
        {
            var found = expressions.Find(e => e.name == name);
            if (found != null) return found;
            var known = string.Join(", ", expressions.ConvertAll(e => e.name));
            throw new InvalidOperationException($"FacialExpressions: no expression '{name}' (known: {known})");
        }

        static void Validate(Expression expression, string source)
        {
            if (string.IsNullOrEmpty(expression.name))
                throw new InvalidOperationException($"FacialExpressions: {source} has an expression without a name");
            if (expression.shapes == null || expression.shapes.Count == 0)
                throw new InvalidOperationException($"FacialExpressions: {source}: '{expression.name}' has no shapes");
            foreach (var s in expression.shapes)
            {
                if (string.IsNullOrEmpty(s.shape))
                    throw new InvalidOperationException($"FacialExpressions: {source}: '{expression.name}' has a shape without a name");
                if (!(s.weight >= 0f && s.weight <= 1f))
                    throw new InvalidOperationException(
                        $"FacialExpressions: {source}: '{expression.name}'.{s.shape} weight {s.weight} is outside 0..1");
            }
        }
    }
}
