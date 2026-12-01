using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Autodesk.Revit.UI;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI.Selection;
using System.Windows.Forms;
namespace ClassLibrary1

{
    [Autodesk.Revit.Attributes.Transaction(Autodesk.Revit.Attributes.TransactionMode.Manual)]
    public class Class1 : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIDocument uidoc = commandData.Application.ActiveUIDocument;
            Document doc = uidoc.Document;

            Transaction trans = new Transaction(doc);
            trans.Start("instance binding");
            //create new parameter file
            FileStream fileStream = File.Create("E:\\ShareParameter.txt");
            fileStream.Close();
            //bind the file to BIM model
            doc.Application.SharedParametersFilename = "E:\\ShareParameter.txt";
            DefinitionFile defFile = doc.Application.OpenSharedParameterParameterFile(); // Lỗi gõ nhầm, sửa lại ở dưới
            bool bindResult = SetNewParameterToTypeWall(uidoc.Application, defFile);
            //call the method to add new parameter
            if (bindResult == true)
                MessageBox.Show("Successfully add the new parameter \"Note\" by instance binding!");
            trans.Commit();
            return Result.Succeeded;
        }
    }
}