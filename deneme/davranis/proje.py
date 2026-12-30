# Yalnız XCUITest hedefi olan küçük Xcode projesini yazar
import os, plistlib, sys
D, KAYNAK = sys.argv[1], sys.argv[2]; P = f'{D}/Davranis.xcodeproj'; os.makedirs(P + '/xcshareddata/xcschemes', exist_ok=True)
I = lambda n: 'D0000000000000000000%04d' % n
bs = {'SDKROOT': 'iphoneos', 'IPHONEOS_DEPLOYMENT_TARGET': '16.0', 'SWIFT_VERSION': '5.0', 'TARGETED_DEVICE_FAMILY': '1', 'PRODUCT_NAME': '$(TARGET_NAME)', 'PRODUCT_BUNDLE_IDENTIFIER': 'com.umitgonca.davranistest', 'GENERATE_INFOPLIST_FILE': 'YES', 'CODE_SIGN_IDENTITY': '-', 'CODE_SIGN_STYLE': 'Manual', 'ONLY_ACTIVE_ARCH': 'YES', 'SUPPORTED_PLATFORMS': 'iphonesimulator iphoneos', 'LD_RUNPATH_SEARCH_PATHS': ['$(inherited)', '@executable_path/Frameworks', '@loader_path/Frameworks']}
o = {
 I(1): {'isa': 'PBXProject', 'buildConfigurationList': I(2), 'compatibilityVersion': 'Xcode 14.0', 'developmentRegion': 'en', 'hasScannedForEncodings': '0', 'knownRegions': ['en', 'Base'], 'mainGroup': I(3), 'productRefGroup': I(4), 'projectDirPath': '', 'projectRoot': '', 'targets': [I(5)], 'attributes': {'LastUpgradeCheck': '1600'}},
 I(2): {'isa': 'XCConfigurationList', 'buildConfigurations': [I(6)], 'defaultConfigurationIsVisible': '0', 'defaultConfigurationName': 'Debug'},
 I(6): {'isa': 'XCBuildConfiguration', 'name': 'Debug', 'buildSettings': {}},
 I(3): {'isa': 'PBXGroup', 'children': [I(7), I(4)], 'sourceTree': '<group>'},
 I(4): {'isa': 'PBXGroup', 'children': [I(8)], 'name': 'Products', 'sourceTree': '<group>'},
 I(7): {'isa': 'PBXFileReference', 'lastKnownFileType': 'sourcecode.swift', 'name': 'Davranis.swift', 'path': KAYNAK, 'sourceTree': '<absolute>'},
 I(8): {'isa': 'PBXFileReference', 'explicitFileType': 'wrapper.cfbundle', 'includeInIndex': '0', 'path': 'Davranis.xctest', 'sourceTree': 'BUILT_PRODUCTS_DIR'},
 I(5): {'isa': 'PBXNativeTarget', 'name': 'Davranis', 'productName': 'Davranis', 'productReference': I(8), 'productType': 'com.apple.product-type.bundle.ui-testing', 'buildConfigurationList': I(9), 'buildPhases': [I(10), I(11)], 'buildRules': [], 'dependencies': []},
 I(9): {'isa': 'XCConfigurationList', 'buildConfigurations': [I(12)], 'defaultConfigurationIsVisible': '0', 'defaultConfigurationName': 'Debug'},
 I(12): {'isa': 'XCBuildConfiguration', 'name': 'Debug', 'buildSettings': bs},
 I(10): {'isa': 'PBXSourcesBuildPhase', 'buildActionMask': '2147483647', 'files': [I(13)], 'runOnlyForDeploymentPostprocessing': '0'},
 I(11): {'isa': 'PBXFrameworksBuildPhase', 'buildActionMask': '2147483647', 'files': [], 'runOnlyForDeploymentPostprocessing': '0'},
 I(13): {'isa': 'PBXBuildFile', 'fileRef': I(7)}}
plistlib.dump({'archiveVersion': '1', 'classes': {}, 'objectVersion': '56', 'objects': o, 'rootObject': I(1)}, open(P + '/project.pbxproj', 'wb'))
r = f'<BuildableReference BuildableIdentifier="primary" BlueprintIdentifier="{I(5)}" BuildableName="Davranis.xctest" BlueprintName="Davranis" ReferencedContainer="container:Davranis.xcodeproj"></BuildableReference>'
open(P + '/xcshareddata/xcschemes/Davranis.xcscheme', 'w').write(f'<?xml version="1.0" encoding="UTF-8"?>\n<Scheme LastUpgradeVersion="1600" version="1.7"><BuildAction parallelizeBuildables="YES" buildImplicitDependencies="YES"><BuildActionEntries><BuildActionEntry buildForTesting="YES" buildForRunning="NO" buildForProfiling="NO" buildForArchiving="NO" buildForAnalyzing="NO">{r}</BuildActionEntry></BuildActionEntries></BuildAction><TestAction buildConfiguration="Debug" selectedDebuggerIdentifier="" selectedLauncherIdentifier="Xcode.IDEFoundation.Launcher.PosixSpawn" shouldUseLaunchSchemeArgsEnv="YES"><Testables><TestableReference skipped="NO">{r}</TestableReference></Testables></TestAction></Scheme>\n')
