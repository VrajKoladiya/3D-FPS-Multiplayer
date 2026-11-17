using UnityEngine;
using TMPro;

namespace TPSBR.UI
{
	public class UICompass : UIWidget
	{
		// PRIVATE MEMBERS

		[Header("Compass References")]
		[SerializeField]
		private RectTransform   _compassStrip;
		[SerializeField]
		private TextMeshProUGUI _headingText;
		[SerializeField]
		private float           _pixelsPerDegree = 3.5f;

		private float _currentHeading;

		// PUBLIC METHODS

		public void UpdateCompass(float targetHeading)
		{
			targetHeading = (targetHeading % 360f + 360f) % 360f;
			_currentHeading = Mathf.LerpAngle(_currentHeading, targetHeading, Time.deltaTime * 20f);

			if (_compassStrip != null)
			{
				_compassStrip.anchoredPosition = new Vector2(-_currentHeading * _pixelsPerDegree, 0f);
			}

			if (_headingText != null)
			{
				int deg = Mathf.RoundToInt(_currentHeading) % 360;
				_headingText.text = $"{deg:000}° {GetCardinal(deg)}";
			}
		}

		// PRIVATE METHODS

		private string GetCardinal(int degrees)
		{
			if (degrees >= 338 || degrees < 23)  return "N";
			if (degrees >= 23  && degrees < 68)  return "NE";
			if (degrees >= 68  && degrees < 113) return "E";
			if (degrees >= 113 && degrees < 158) return "SE";
			if (degrees >= 158 && degrees < 203) return "S";
			if (degrees >= 203 && degrees < 248) return "SW";
			if (degrees >= 248 && degrees < 293) return "W";
			return "NW";
		}
	}
}
