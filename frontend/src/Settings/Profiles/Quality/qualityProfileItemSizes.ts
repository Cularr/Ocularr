import roundNumber from 'Utilities/Number/roundNumber';
import { SizeField } from './qualityProfileItemFailures';

export const MIN = 0;
export const MAX = 150;
export const SLIDER_STEP = 0.0001;
const SLIDER_DECIMAL_PLACES = 4;
const SLIDER_EXPONENT = 4;
const COARSE_FROM = 75;
const COARSE_STEP = 5;
const STEP_EPSILON = 0.000001;

export const KEY_DIRECTIONS: Record<string, number> = {
  ArrowLeft: -1,
  ArrowDown: -1,
  Left: -1,
  Down: -1,
  ArrowRight: 1,
  ArrowUp: 1,
  Right: 1,
  Up: 1,
};

export const SIZE_FIELDS: SizeField[] = ['minSize', 'preferredSize', 'maxSize'];

export interface SizeProps {
  minSize: number | null;
  preferredSize: number | null;
  maxSize: number | null;
}

function getDecimalPlaces(value: number | null): number {
  if (value == null || value < 1) {
    return 3;
  }

  if (value < 5) {
    return 2;
  }

  return value < 15 ? 1 : 0;
}

export function getStep(value: number | null): number {
  return value != null && value >= COARSE_FROM
    ? COARSE_STEP
    : Math.pow(10, getDecimalPlaces(value) * -1);
}

function roundSize(value: number): number {
  return value >= COARSE_FROM
    ? Math.round(value / COARSE_STEP) * COARSE_STEP
    : roundNumber(value, getDecimalPlaces(value));
}

export function roundSizes({
  minSize,
  preferredSize,
  maxSize,
}: SizeProps): SizeProps {
  return {
    minSize: minSize == null ? null : roundSize(minSize),
    preferredSize: preferredSize == null ? null : roundSize(preferredSize),
    maxSize: maxSize == null ? null : roundSize(maxSize),
  };
}

function toSliderValue(value: number): number {
  return roundNumber(
    Math.pow(value, 1 / SLIDER_EXPONENT),
    SLIDER_DECIMAL_PLACES
  );
}

function fromSliderValue(value: number): number {
  return roundSize(Math.pow(value, SLIDER_EXPONENT));
}

export function getSliderSize(
  field: SizeField,
  sliderValue: number
): number | null {
  if (
    (field === 'preferredSize' || field === 'maxSize') &&
    sliderValue >= SLIDER_MAX
  ) {
    return null;
  }

  return fromSliderValue(sliderValue);
}

export function stepSize(
  field: SizeField,
  sizes: SizeProps,
  direction: number
): number | null {
  const size = sizes[field];
  const isUnlimited =
    field === 'maxSize' ? !size : field === 'preferredSize' && size == null;

  if (isUnlimited && direction > 0) {
    return size;
  }

  const start = field === 'preferredSize' ? sizes.maxSize || MAX : MAX;
  const value = isUnlimited ? start : size ?? MIN;
  const step = getStep(direction < 0 ? value - STEP_EPSILON : value);

  return roundSize(Math.min(MAX, Math.max(MIN, value + direction * step)));
}

function getSliderValue(value: number | null, defaultValue: number): number {
  return value == null ? defaultValue : toSliderValue(value);
}

export function getSliderSizes({
  minSize,
  preferredSize,
  maxSize,
}: SizeProps): SizeProps {
  const sliderMaxSize = maxSize ? toSliderValue(maxSize) : SLIDER_MAX;

  return {
    minSize: getSliderValue(minSize, MIN),
    preferredSize: getSliderValue(preferredSize, sliderMaxSize),
    maxSize: sliderMaxSize,
  };
}

export function adjustSizes(field: SizeField, sizes: SizeProps): SizeProps {
  const { minSize, preferredSize } = sizes;
  const maxSize = sizes.maxSize || null;

  if (field === 'minSize') {
    const newPreferredSize =
      preferredSize == null ? null : Math.max(preferredSize, minSize ?? MIN);

    return {
      minSize,
      preferredSize: newPreferredSize,
      maxSize:
        maxSize == null
          ? null
          : Math.max(maxSize, newPreferredSize ?? minSize ?? MIN),
    };
  }

  if (field === 'maxSize') {
    if (maxSize == null) {
      return { minSize, preferredSize, maxSize };
    }

    const newPreferredSize =
      preferredSize == null ? null : Math.min(preferredSize, maxSize);

    return {
      minSize:
        minSize == null ? null : Math.min(minSize, newPreferredSize ?? maxSize),
      preferredSize: newPreferredSize,
      maxSize,
    };
  }

  if (preferredSize == null) {
    return { minSize, preferredSize, maxSize };
  }

  return {
    minSize: minSize == null ? null : Math.min(minSize, preferredSize),
    preferredSize,
    maxSize: maxSize == null ? null : Math.max(maxSize, preferredSize),
  };
}

export const SLIDER_MAX = toSliderValue(MAX);
