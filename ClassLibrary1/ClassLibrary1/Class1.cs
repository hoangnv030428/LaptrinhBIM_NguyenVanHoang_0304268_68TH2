using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;

namespace THUCHANH_6_11
{
    [Transaction(TransactionMode.Manual)]
    public class Class1 : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIDocument uidoc = commandData.Application.ActiveUIDocument;
            Document doc = uidoc.Document;
            Autodesk.Revit.ApplicationServices.Application app = commandData.Application.Application;
            Selection selElement = uidoc.Selection;

            string[] paramNames =
            {
                "ElementID",
                "Position_X1",
                "Position_Y1",
                "Position_Z1",
                "Position_X2",
                "Position_Y2",
                "Position_Z2"
            };

            string sharedParamFile = @"E:\ShareParameter.txt";
            string groupName = "PositionTextGroup";

            try
            {
                if (!File.Exists(sharedParamFile))
                {
                    using (File.Create(sharedParamFile)) { }
                }

                app.SharedParametersFilename = sharedParamFile;
                DefinitionFile defFile = app.OpenSharedParameterFile();
                if (defFile == null)
                {
                    Autodesk.Revit.UI.TaskDialog.Show("Lỗi", "Không mở được file Shared Parameter.");
                    return Result.Failed;
                }

                DefinitionGroup defGroup = defFile.Groups.get_Item(groupName) ?? defFile.Groups.Create(groupName);

                CategorySet catSet = app.Create.NewCategorySet();
                Category wallCat = Category.GetCategory(doc, BuiltInCategory.OST_Walls);
                if (wallCat != null)
                {
                    catSet.Insert(wallCat);
                }

                StringBuilder strTemp = new StringBuilder();

                using (Transaction trans = new Transaction(doc, "Create and Write Wall Position Text Parameters"))
                {
                    trans.Start();

                    foreach (string pName in paramNames)
                    {
                        ExternalDefinition def = defGroup.Definitions.get_Item(pName) as ExternalDefinition;
                        if (def == null)
                        {
                            ExternalDefinitionCreationOptions opt = new ExternalDefinitionCreationOptions(pName, SpecTypeId.String.Text);
                            def = defGroup.Definitions.Create(opt) as ExternalDefinition;
                        }

                        if (!doc.ParameterBindings.Contains(def))
                        {
                            InstanceBinding binding = app.Create.NewInstanceBinding(catSet);
                            doc.ParameterBindings.Insert(def, binding, GroupTypeId.Text);
                        }
                    }

                    foreach (ElementId eleId in selElement.GetElementIds())
                    {
                        Element elem = doc.GetElement(eleId);
                        if (!(elem is Wall wall)) continue;

                        string x1 = "", y1 = "", z1 = "", x2 = "", y2 = "", z2 = "";

                        LocationCurve locationCurve = wall.Location as LocationCurve;
                        if (locationCurve != null && locationCurve.Curve is Line locationLine)
                        {
                            XYZ startPoint = locationLine.GetEndPoint(0);
                            XYZ endPoint = locationLine.GetEndPoint(1);

                            x1 = startPoint.X.ToString();
                            y1 = startPoint.Y.ToString();
                            z1 = startPoint.Z.ToString();

                            x2 = endPoint.X.ToString();
                            y2 = endPoint.Y.ToString();
                            z2 = endPoint.Z.ToString();
                        }

                        SetParamValue(wall, "ElementID", wall.Id.IntegerValue.ToString());
                        SetParamValue(wall, "Position_X1", x1);
                        SetParamValue(wall, "Position_Y1", y1);
                        SetParamValue(wall, "Position_Z1", z1);
                        SetParamValue(wall, "Position_X2", x2);
                        SetParamValue(wall, "Position_Y2", y2);
                        SetParamValue(wall, "Position_Z2", z2);

                        strTemp.AppendLine($"Wall ID: {wall.Id.IntegerValue} -> X1={x1}, Y1={y1}, Z1={z1} | X2={x2}, Y2={y2}, Z2={z2}");
                    }

                    trans.Commit();
                }

                Autodesk.Revit.UI.TaskDialog.Show("Kết quả", strTemp.Length > 0 ? strTemp.ToString() : "Đã tạo tham số cho Wall. Hãy chọn đối tượng Wall để ghi dữ liệu.");
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                message = ex.Message;
                Autodesk.Revit.UI.TaskDialog.Show("Lỗi", ex.Message);
                return Result.Failed;
            }
        }

        private void SetParamValue(Element elem, string paramName, string value)
        {
            Autodesk.Revit.DB.Parameter p = elem.LookupParameter(paramName);
            if (p != null && !p.IsReadOnly && p.StorageType == StorageType.String)
            {
                p.Set(value);
            }
        }
    }
}