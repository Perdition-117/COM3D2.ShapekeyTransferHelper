using System;
using System.Collections.Generic;
using System.Linq;
using I2.Loc;
using ShapekeyTransferHelper.Gui;
using UnityEngine;

namespace ShapekeyTransferHelper;

partial class ShapekeyTransferHelper {
	private static readonly HashSet<MPN> IgnoredSlots = new() {
		Mpn.body,
		Mpn.moza,
		Mpn.hairf,
		Mpn.hairr,
		Mpn.hairs,
		Mpn.hairt,
		Mpn.hairaho,
	};

	private static readonly List<string> BodySlots = new();

	private readonly GuiWindow _window;
	private bool _isProcessing = false;
	private bool _creatingSourceBody = false;
	private Vector2 _slotScrollPosition;
	private Vector2 _shapekeyScrollPosition;
	private string _shapekeyFilter = string.Empty;

	private string _selectedBody;
	private List<string> _availableShapekeys;
	private readonly Dictionary<string, bool> _selectedShapekeys = new();

	private void Update() {
		if (GameMain.Instance.GetNowSceneName() == "SceneEdit" && IsHotKeyDown()) {
			_window.Visible = !_window.Visible;
			if (_window.Visible) {
				CheckPaths();
			}
		}
	}

	private bool IsHotKeyDown() =>
		Input.GetKey(KeyCode.LeftControl) &&
		Input.GetKey(KeyCode.LeftShift) &&
		Input.GetKeyDown(KeyCode.T);

	private void OnGUI() {
		_window.Render();
	}

	private void WindowFunction(int id) {
		if (!_creatingSourceBody) {
			DrawMainView();
		} else {
			DrawCreateSourceView();
		}
	}

	private void DrawMainView() {
		GUILayout.Label("Transfer shapekeys", GuiSkin.HeadingStyle);

		GUILayout.Label("Current items", GuiSkin.BoxHeadingStyle);
		_slotScrollPosition = GUILayout.BeginScrollView(_slotScrollPosition, GuiSkin.HeadingBoxStyle);
		{
			var maid = SceneEdit.Instance.maid;
			if (maid?.body0) {
				foreach (var slotName in BodySlots) {
					var bodySlot = maid.body0.GetSlot(slotName);
					if (bodySlot?.obj == null || IgnoredSlots.Contains(bodySlot.m_ParentMPN)) {
						continue;
					}

					GUILayout.BeginHorizontal();
					{
						GUILayout.Label(GetMaidPropLabel(bodySlot.m_ParentMPN) ?? bodySlot.Category, GUILayout.Width(120));
						GUILayout.Label(bodySlot.m_strModelFileName);
						GUI.enabled = _hasBlenderExecutable && _hasSourceBody && !_isProcessing;
						if (GUILayout.Button("Shape", GUILayout.Width(80))) {
							try {
								TransferShapekeys(bodySlot.m_strModelFileName);
							} catch (Exception e) {
								ErrorMessageBox(e.Message);
							}
						}
						GUI.enabled = true;
					}
					GUILayout.EndHorizontal();
				}
			}
		}
		GUILayout.EndScrollView();

		GUILayout.BeginHorizontal();
		{
			if (_isProcessing) {
				GUILayout.Label("Processing...");
			} else if (!_hasBlenderExecutable) {
				GUILayout.Label("<color=#ff2020>Blender executable not found</color>");
			} else if (!_hasSourceBody) {
				GUILayout.Label("<color=#ff2020>Source body not found</color>");
			}

			GUILayout.FlexibleSpace();

			if (GUILayout.Button("Create source body", GUILayout.Width(180))) {
				var bodySkin = SceneEdit.Instance.maid.body0.GetSlot("body");
				_selectedBody = bodySkin.m_strModelFileName;
				_availableShapekeys = bodySkin.morph.hash.Keys
					.Cast<string>()
					.Where(e => !BaseShapekeys.Contains(e))
					.ToList();
				_availableShapekeys.Sort();
				_selectedShapekeys.Clear();
				_creatingSourceBody = true;
			}

			if (GUILayout.Button("Close", GUILayout.Width(80))) {
				_window.Visible = false;
			}
		}
		GUILayout.EndHorizontal();
	}

	private void DrawCreateSourceView() {
		GUILayout.Label("Create source body", GuiSkin.HeadingStyle);

		GUILayout.Label($"Available shapekeys ({_selectedBody})", GuiSkin.BoxHeadingStyle);
		_shapekeyScrollPosition = GUILayout.BeginScrollView(_shapekeyScrollPosition, GuiSkin.HeadingBoxStyle);
		{
			var maid = SceneEdit.Instance.maid;
			if (maid?.body0) {
				foreach (var shapekey in _availableShapekeys.Where(e => e.IndexOf(_shapekeyFilter, StringComparison.OrdinalIgnoreCase) >= 0)) {
					_selectedShapekeys.TryGetValue(shapekey, out var isSelected);
					_selectedShapekeys[shapekey] = GUILayout.Toggle(isSelected, shapekey);
				}
			}
		}
		GUILayout.EndScrollView();

		GUILayout.BeginHorizontal(GUI.skin.box);
		{
			if (_selectedShapekeys.Any(e => !e.Value)) {
				SelectShapekeys("Select all", true);
			} else {
				SelectShapekeys("Select none", false);
			}

			void SelectShapekeys(string title, bool select) {
				if (GUILayout.Button(title, GUILayout.Width(120))) {
					foreach (var bodySlot in _availableShapekeys) {
						_selectedShapekeys[bodySlot] = select;
					}
				}
			}

			GUILayout.FlexibleSpace();

			GUILayout.Label("Filter:");
			_shapekeyFilter = GUILayout.TextField(_shapekeyFilter, GUILayout.Width(200));
		}
		GUILayout.EndHorizontal();

		GUILayout.BeginHorizontal();
		{
			var isAnyShapekeySelected = _selectedShapekeys.Any(e => e.Value);

			if (_isProcessing) {
				GUILayout.Label("Processing...");
			} else if (!isAnyShapekeySelected) {
				GUILayout.Label("<color=#ff2020>Select one or more shapekeys</color>");
			} else if (!_hasBlenderExecutable) {
				GUILayout.Label("<color=#ff2020>Blender executable not found</color>");
			}

			GUILayout.FlexibleSpace();

			GUI.enabled = isAnyShapekeySelected && !_isProcessing;
			if (GUILayout.Button("Create", GUILayout.Width(90))) {
				var selectedShapekeys = _selectedShapekeys
					.Where(e => e.Value)
					.Select(e => e.Key)
					.ToArray();
				try {
					CreateSourceBody(_selectedBody, selectedShapekeys);
				} catch (Exception e) {
					ErrorMessageBox(e.Message);
				}
			}
			GUI.enabled = true;

			if (GUILayout.Button("Back", GUILayout.Width(80))) {
				_creatingSourceBody = false;
			}
		}
		GUILayout.EndHorizontal();
	}

	private static string GetMaidPropLabel(MPN maidProp) {
		if (maidProp == Mpn.chikubicolor) {
			maidProp = Mpn.chikubi;
		}
		if (SceneEditInfo.m_dicPartsTypePair.TryGetValue(maidProp, out var categoryName)) {
			return LocalizationManager.GetTranslation("SceneEdit/カテゴリー/サブ/" + categoryName.m_strBtnPartsTypeName);
		} else {
			return null;
		}
	}
}
