const fs = require('fs');

// 1. Strings.resx: Add Nav_OnlineFixes
const resx = 'C:/Users/Flynn/Projects/DataJackUI.Net/src/DataJackUIGui/Resources/Strings.resx';
let content = fs.readFileSync(resx, 'utf8');
if (!content.includes('Nav_OnlineFixes')) {
  content = content.replace(
    '</root>',
    '  <data name="Nav_OnlineFixes" xml:space="preserve"><value>Online Fixes</value></data>\n</root>'
  );
  fs.writeFileSync(resx, content, 'utf8');
  console.log('Added Nav_OnlineFixes to Strings.resx');
}

// 2. MainWindow.xaml: Add navigation item under Game Fixes
const mw = 'C:/Users/Flynn/Projects/DataJackUI.Net/src/DataJackUIGui/MainWindow.xaml';
let mwContent = fs.readFileSync(mw, 'utf8');
const fixesNav = `                    <ui:NavigationViewItem Content="{x:Static res:Strings.Nav_Fixes}" TargetPageType="{x:Type views:FixesView}">
                        <ui:NavigationViewItem.Icon>
                            <ui:SymbolIcon Symbol="ShieldTask24" />
                        </ui:NavigationViewItem.Icon>
                    </ui:NavigationViewItem>`;

const onlineNav = `                    <ui:NavigationViewItem Content="{x:Static res:Strings.Nav_Fixes}" TargetPageType="{x:Type views:FixesView}">
                        <ui:NavigationViewItem.Icon>
                            <ui:SymbolIcon Symbol="ShieldTask24" />
                        </ui:NavigationViewItem.Icon>
                    </ui:NavigationViewItem>
                    <ui:NavigationViewItem Content="{x:Static res:Strings.Nav_OnlineFixes}" TargetPageType="{x:Type views:OnlineFixesView}">
                        <ui:NavigationViewItem.Icon>
                            <ui:SymbolIcon Symbol="Globe24" />
                        </ui:NavigationViewItem.Icon>
                    </ui:NavigationViewItem>`;

if (mwContent.includes(fixesNav) && !mwContent.includes('OnlineFixesView')) {
  mwContent = mwContent.replace(fixesNav, onlineNav);
  fs.writeFileSync(mw, mwContent, 'utf8');
  console.log('Added OnlineFixesView to MainWindow.xaml');
}

// 3. App.xaml.cs: Register OnlineFixesViewModel and OnlineFixesView in DI
const app = 'C:/Users/Flynn/Projects/DataJackUI.Net/src/DataJackUIGui/App.xaml.cs';
let appContent = fs.readFileSync(app, 'utf8');
if (!appContent.includes('OnlineFixesViewModel')) {
  appContent = appContent.replace(
    'services.AddSingleton<FixesViewModel>();',
    'services.AddSingleton<FixesViewModel>();\n                services.AddSingleton<OnlineFixesViewModel>();'
  );
  appContent = appContent.replace(
    'services.AddSingleton<FixesView>();',
    'services.AddSingleton<FixesView>();\n                services.AddSingleton<OnlineFixesView>();'
  );
  appContent = appContent.replace(
    '_host.Services.GetRequiredService<FixesViewModel>().RequestSignIn = navigateToSignIn;',
    '_host.Services.GetRequiredService<FixesViewModel>().RequestSignIn = navigateToSignIn;\n        _host.Services.GetRequiredService<OnlineFixesViewModel>().RequestSignIn = navigateToSignIn;'
  );
  fs.writeFileSync(app, appContent, 'utf8');
  console.log('Registered OnlineFixes in App.xaml.cs');
}
