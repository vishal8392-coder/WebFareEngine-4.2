using System;
using System.Collections;
using System.ComponentModel;
using System.Configuration.Install;
using System.EnterpriseServices;
using System.IO;


namespace WebFareNavitaire
{
	/// <summary>
	/// Summary description for WebFarePluginInstaller.
	/// </summary>
	[RunInstaller(true)]
	public class WebFarePluginInstaller : System.Configuration.Install.Installer
	{
		/// <summary>
		/// Required designer variable.
		/// </summary>
		private System.ComponentModel.Container components = null;

		public WebFarePluginInstaller()
		{
			// This call is required by the Designer.
			InitializeComponent();

			// TODO: Add any initialization after the InitializeComponent call
		}

		/// <summary> 
		/// Clean up any resources being used.
		/// </summary>
		protected override void Dispose( bool disposing )
		{
			if( disposing )
			{
				if(components != null)
				{
					components.Dispose();
				}
			}
			base.Dispose( disposing );
		}


		public override void Install(System.Collections.IDictionary stateSaver)
		{
			try 
			{
				string AppID = null;
				string TypeLib = null;

				// Get the location of the current assembly
				string Assembly = GetType().Assembly.Location;

				// Install the application
				RegistrationHelper rh = new RegistrationHelper ();
				rh.InstallAssembly (Assembly, ref AppID, ref TypeLib,
									InstallationFlags.FindOrCreateTargetApplication);



				// Save the state - you will need this for the uninstall
				stateSaver.Add ("AppID", AppID);
				stateSaver.Add ("Assembly", Assembly);



			}
			catch(Exception ex)
			{
				StreamWriter sw = File.AppendText ("InstallError.log");
				sw.WriteLine ("Uninstall Error: {0}", ex.Message);

				// If the installer catches the exception it will display 
				// an error message.  Show a friendly error message

				throw new ApplicationException(	"Error installing the middle tier", ex);
			}

		}

		public override void Uninstall( System.Collections.IDictionary savedState)
		{
			try 
			{
				// Get the state created when the app was installed
				string AppID = (string)savedState["AppID"];
				string Assembly = (string)savedState["Assembly"];

				// Uninstall the app
				RegistrationHelper rh = new RegistrationHelper ();
				rh.UninstallAssembly (Assembly, AppID);
			}
			catch ( Exception ex)
			{
				// Don't allow unhandled exceptions during uninstall
				StreamWriter sw = File.AppendText ("InstallError.log");
				sw.WriteLine ("Uninstall Error: {0}", ex.Message);
			}
		}




		#region Component Designer generated code
		/// <summary>
		/// Required method for Designer support - do not modify
		/// the contents of this method with the code editor.
		/// </summary>
		private void InitializeComponent()
		{
			components = new System.ComponentModel.Container();
		}
		#endregion
	}
}
