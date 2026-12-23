/*
BSD 3-Clause License

Copyright (c) 2024, Jooty

Redistribution and use in source and binary forms, with or without
modification, are permitted provided that the following conditions are met:

1. Redistributions of source code must retain the above copyright notice, this
   list of conditions and the following disclaimer.

2. Redistributions in binary form must reproduce the above copyright notice,
   this list of conditions and the following disclaimer in the documentation
   and/or other materials provided with the distribution.

3. Neither the name of the copyright holder nor the names of its
   contributors may be used to endorse or promote products derived from
   this software without specific prior written permission.
*/

using Imcodec.ObjectProperty.CodeGen;
using Imcodec.ObjectProperty.CodeGen.Definitions;
using Imcodec.ObjectProperty.CodeGen.JSON;

namespace Imcodec.Test.CodeGen;

public class CodeGenTest {

    private const string JSON_DUMP_PATH = "CodeGen/Inputs/r806919_Wizard_1_610.json";

    [Fact]
    public void GenerateFromJsonManifestTest() {
        var jsonDump = GetJsonDump();
        Assert.NotNull(jsonDump);

        var compiler = new JsonToCsharpCompiler();
        var classDefinitions = compiler.Compile(jsonDump);

        Assert.NotEmpty(classDefinitions);

        // Duplicate classes are not removed with just the JSON compiler.
        // Removing duplicates is done in the CodeGen pipeline. 2748 total, 2239 with duplicates removed.
        Assert.Equal(2748, classDefinitions.Length);

        var classDefinition = classDefinitions[23];
        Assert.Equal("PetSnackBehaviorTemplate", classDefinition.Name);
        Assert.Equal((double) 1956226406, classDefinition.Hash);
    }

    [Fact]
    public void PlainPropertyBesideItsFullTwinKeepsItsOwnNameTest() {
        const string json = """
        {"version": 2, "classes": {"1": {"name": "class Info", "bases": ["PropertyClass"], "hash": 1, "properties": {
          "m_templateID.m_full": {"type": "unsigned __int64", "id": 0, "offset": 72, "flags": 7, "container": "Static", "dynamic": false, "singleton": false, "pointer": false, "hash": 11},
          "m_templateID": {"type": "unsigned int", "id": 1, "offset": 296, "flags": 7, "container": "Static", "dynamic": false, "singleton": false, "pointer": false, "hash": 12}
        }}}}
        """;

        var definition = Assert.IsType<PropertyClassDefinition>(Assert.Single(new JsonToCsharpCompiler().Compile(json)));

        Assert.Equal(["m_templateID", "m_templateID_plain"], definition.AllProperties.Select(p => p.Name));
        Assert.Equal(["GID", "uint"], definition.AllProperties.Select(p => p.CsharpType));
    }

    [Fact]
    public void ListOfEnumIsReadAndWrittenAsAListTest() {
        const string json = """
        {"version": 2, "classes": {"1": {"name": "class Info", "bases": ["PropertyClass"], "hash": 1, "properties": {
          "m_kinds": {"type": "enum Info::Kind", "id": 0, "offset": 72, "flags": 2097159, "container": "List", "dynamic": true, "singleton": false, "pointer": false, "hash": 11, "enum_options": {"K_A": 0, "K_B": 28}},
          "m_kind": {"type": "enum Info::Kind", "id": 1, "offset": 88, "flags": 2097159, "container": "Static", "dynamic": false, "singleton": false, "pointer": false, "hash": 12, "enum_options": {"K_A": 0, "K_B": 28}}
        }}}}
        """;

        var definitions = new JsonToCsharpCompiler().Compile(json);
        var definition = Assert.Single(definitions.OfType<PropertyClassDefinition>());
        var kind = definition.AllProperties[1].CsharpType;

        Assert.Equal($"List<{kind}>", definition.AllProperties[0].CsharpType);
        Assert.All(definitions.OfType<EnumDefinition>(), e => Assert.Equal(kind, e.Name));

        definition.ExclusiveProperties = [definition.AllProperties[0]];
        var code = PropertyClassSerializationGenerator.GenerateSerializationMethods(definition);
        Assert.Contains("ReadVectorSize(reader, serializer)", code);
        Assert.Contains("m_kinds.Add(item_m_kinds);", code);
        Assert.Contains("WriteVectorSize(writer, m_kinds.Count, serializer)", code);
        Assert.Contains("writer.WriteUInt32((uint)(int)item);", code);
    }

    private static string? GetJsonDump() {
        // Check to see if the file exists.
        var filePath = $"{Directory.GetCurrentDirectory()}/{JSON_DUMP_PATH}";
        if (!File.Exists(filePath)) {
            return null;
        }

        return File.ReadAllText(filePath);
    }

}
