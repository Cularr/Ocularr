import React, {
  HTMLProps,
  KeyboardEvent,
  useCallback,
  useRef,
  useState,
} from 'react';
import ReactSlider from 'react-slider';
import FormInputHelpText from 'Components/Form/FormInputHelpText';
import NumberInput from 'Components/Form/NumberInput';
import Popover from 'Components/Tooltip/Popover';
import { tooltipPositions } from 'Helpers/Props';
import QualityDefinitionLimits from 'Settings/Quality/Definition/QualityDefinitionLimits';
import { InputChanged } from 'typings/inputs';
import { Failure } from 'typings/pending';
import formatBytes from 'Utilities/Number/formatBytes';
import translate from 'Utilities/String/translate';
import {
  emptyItemFailures,
  ItemFailures,
  SizeField,
} from './qualityProfileItemFailures';
import {
  adjustSizes,
  getSliderSize,
  getSliderSizes,
  getStep,
  KEY_DIRECTIONS,
  MAX,
  MIN,
  roundSizes,
  SIZE_FIELDS,
  SizeProps,
  SLIDER_MAX,
  SLIDER_STEP,
  stepSize,
} from './qualityProfileItemSizes';
import styles from './QualityProfileItemSize.module.css';

const PAGES_PER_CHAPTER = 30;

export interface SizeChanged extends SizeProps {
  qualityId: number;
}

interface PendingSizeChange {
  field: SizeField;
  sizes: SizeProps;
}

export interface QualityProfileItemSizeProps {
  id: number;
  minSize: number | null;
  preferredSize: number | null;
  maxSize: number | null;
  failures?: ItemFailures;
  onSizeChange: (props: SizeChanged) => void;
}

function trackRenderer({ key, ...props }: HTMLProps<HTMLDivElement>) {
  return <div key={key} {...props} className={styles.track} />;
}

function renderFailures(failures: Failure[], isError: boolean) {
  return failures.map((failure, index) => {
    return (
      <FormInputHelpText
        key={`${isError ? 'error' : 'warning'}-${index}`}
        text={failure.message}
        isError={isError}
        isWarning={!isError}
        isCheckInput={false}
      />
    );
  });
}

export default function QualityProfileItemSize({
  id,
  minSize,
  maxSize,
  preferredSize,
  failures = emptyItemFailures(),
  onSizeChange,
}: QualityProfileItemSizeProps) {
  const [sizes, setSizes] = useState<SizeProps>(
    getSliderSizes({ minSize, preferredSize, maxSize })
  );

  const handleSliderChange = useCallback(
    (sliderSizes: [number, number, number], index: number) => {
      const field = SIZE_FIELDS[index];

      setSizes({
        minSize: sliderSizes[0],
        preferredSize: sliderSizes[1],
        maxSize: sliderSizes[2],
      });

      onSizeChange?.({
        qualityId: id,
        ...adjustSizes(field, {
          minSize,
          preferredSize,
          maxSize,
          [field]: getSliderSize(field, sliderSizes[index]),
        }),
      });
    },
    [id, minSize, preferredSize, maxSize, setSizes, onSizeChange]
  );

  const handleThumbKeyDown = useCallback(
    (event: KeyboardEvent<HTMLDivElement>) => {
      const direction =
        event.ctrlKey || event.shiftKey || event.altKey || event.metaKey
          ? undefined
          : KEY_DIRECTIONS[event.key];
      const index = Number(event.currentTarget.dataset.index);

      if (!direction) {
        return;
      }

      event.preventDefault();
      event.stopPropagation();

      const field = SIZE_FIELDS[index];
      const currentSizes = { minSize, preferredSize, maxSize };
      const newSizes = adjustSizes(field, {
        ...currentSizes,
        [field]: stepSize(field, currentSizes, direction),
      });

      setSizes(getSliderSizes(newSizes));

      onSizeChange?.({
        qualityId: id,
        ...newSizes,
      });
    },
    [id, minSize, preferredSize, maxSize, setSizes, onSizeChange]
  );

  const thumbRenderer = useCallback(
    (
      { key, ...props }: HTMLProps<HTMLDivElement>,
      { index }: { index: number }
    ) => {
      return (
        <div
          key={key}
          {...props}
          className={styles.thumb}
          data-index={index}
          onKeyDown={handleThumbKeyDown}
        />
      );
    },
    [handleThumbKeyDown]
  );

  const pendingChange = useRef<PendingSizeChange | null>(null);

  const handleInputChange = useCallback(
    (field: SizeField, value: number | null) => {
      const newSizes = { minSize, preferredSize, maxSize, [field]: value };

      pendingChange.current = { field, sizes: newSizes };
      setSizes(getSliderSizes(newSizes));

      onSizeChange?.({
        qualityId: id,
        ...newSizes,
      });
    },
    [id, minSize, preferredSize, maxSize, setSizes, onSizeChange]
  );

  const handleInputBlur = useCallback(() => {
    if (!pendingChange.current) {
      return;
    }

    const { field, sizes: newSizes } = pendingChange.current;
    const adjustedSizes = adjustSizes(field, roundSizes(newSizes));

    pendingChange.current = null;
    setSizes(getSliderSizes(adjustedSizes));

    onSizeChange?.({
      qualityId: id,
      ...adjustedSizes,
    });
  }, [id, setSizes, onSizeChange]);

  const handleMinSizeChange = useCallback(
    ({ value }: InputChanged<number | null>) => {
      handleInputChange('minSize', value);
    },
    [handleInputChange]
  );

  const handlePreferredSizeChange = useCallback(
    ({ value }: InputChanged<number | null>) => {
      handleInputChange('preferredSize', value);
    },
    [handleInputChange]
  );

  const handleMaxSizeChange = useCallback(
    ({ value }: InputChanged<number | null>) => {
      handleInputChange('maxSize', value);
    },
    [handleInputChange]
  );

  const handleAfterSliderChange = useCallback(() => {
    setSizes(getSliderSizes({ minSize, preferredSize, maxSize }));
  }, [minSize, maxSize, preferredSize, setSizes]);

  const minBytes = (minSize ?? 0) * 1024 * 1024;
  const minChapter = `${formatBytes(minBytes * PAGES_PER_CHAPTER)}/${translate(
    'ChapterShorthand'
  )}`;

  const preferredBytes =
    preferredSize == null ? null : preferredSize * 1024 * 1024;
  const preferredChapter =
    preferredBytes == null
      ? translate('Unlimited')
      : `${formatBytes(preferredBytes * PAGES_PER_CHAPTER)}/${translate(
          'ChapterShorthand'
        )}`;

  const maxBytes = maxSize == null ? null : maxSize * 1024 * 1024;
  const maxChapter = maxBytes
    ? `${formatBytes(maxBytes * PAGES_PER_CHAPTER)}/${translate(
        'ChapterShorthand'
      )}`
    : translate('Unlimited');

  const allFailures = [
    ...failures.errors.minSize,
    ...failures.errors.preferredSize,
    ...failures.errors.maxSize,
    ...failures.warnings.minSize,
    ...failures.warnings.preferredSize,
    ...failures.warnings.maxSize,
  ];

  return (
    <div className={styles.sizeLimit}>
      {/* eslint-disable-next-line @typescript-eslint/ban-ts-comment */}
      {/* @ts-ignore React version mismatch */}
      <ReactSlider
        className={styles.slider}
        min={MIN}
        max={SLIDER_MAX}
        step={SLIDER_STEP}
        minDistance={0}
        value={[sizes.minSize, sizes.preferredSize, sizes.maxSize]}
        withTracks={true}
        // eslint-disable-next-line @typescript-eslint/ban-ts-comment
        // @ts-ignore allowCross is still available in the version currently used
        allowCross={false}
        snapDragDisabled={true}
        pearling={true}
        renderThumb={thumbRenderer}
        renderTrack={trackRenderer}
        onChange={handleSliderChange}
        onAfterChange={handleAfterSliderChange}
      />

      <div className={styles.grid}>
        <div className={styles.column}>
          <span className={styles.caption}>{translate('Minimum')}</span>

          <div className={styles.field}>
            <NumberInput
              className={styles.sizeInput}
              name={`${id}.min`}
              value={minSize ?? MIN}
              min={MIN}
              max={MAX}
              step={getStep(minSize)}
              isFloat={true}
              onChange={handleMinSizeChange}
              onBlur={handleInputBlur}
            />

            <span className={styles.unit}>
              MiB/{translate('PageShorthand')}
            </span>
          </div>

          <Popover
            anchor={<span className={styles.human}>{minChapter}</span>}
            title={translate('MinimumLimits')}
            body={
              <QualityDefinitionLimits
                bytes={minSize ? minBytes : null}
                message={translate('NoMinimumForAnyPageCount')}
              />
            }
            position={tooltipPositions.BOTTOM}
          />
        </div>

        <div className={styles.column}>
          <span className={styles.caption}>{translate('Preferred')}</span>

          <div className={styles.field}>
            <NumberInput
              className={styles.sizeInput}
              name={`${id}.preferred`}
              value={preferredSize}
              min={MIN}
              max={MAX}
              step={getStep(preferredSize)}
              isFloat={true}
              onChange={handlePreferredSizeChange}
              onBlur={handleInputBlur}
            />

            <span className={styles.unit}>
              MiB/{translate('PageShorthand')}
            </span>
          </div>

          <Popover
            anchor={<span className={styles.human}>{preferredChapter}</span>}
            title={translate('PreferredSize')}
            body={
              <QualityDefinitionLimits
                bytes={preferredBytes}
                message={translate('NoLimitForAnyPageCount')}
              />
            }
            position={tooltipPositions.BOTTOM}
          />
        </div>

        <div className={styles.column}>
          <span className={styles.caption}>{translate('Maximum')}</span>

          <div className={styles.field}>
            <NumberInput
              className={styles.sizeInput}
              name={`${id}.max`}
              value={maxSize}
              min={MIN}
              max={MAX}
              step={getStep(maxSize)}
              isFloat={true}
              onChange={handleMaxSizeChange}
              onBlur={handleInputBlur}
            />

            <span className={styles.unit}>
              MiB/{translate('PageShorthand')}
            </span>
          </div>

          <Popover
            anchor={<span className={styles.human}>{maxChapter}</span>}
            title={translate('MaximumLimits')}
            body={
              <QualityDefinitionLimits
                bytes={maxSize ? maxBytes : null}
                message={translate('NoLimitForAnyPageCount')}
              />
            }
            position={tooltipPositions.BOTTOM}
          />
        </div>
      </div>

      {allFailures.length > 0 ? (
        <div className={styles.failures}>
          {renderFailures(failures.errors.minSize, true)}
          {renderFailures(failures.errors.preferredSize, true)}
          {renderFailures(failures.errors.maxSize, true)}
          {renderFailures(failures.warnings.minSize, false)}
          {renderFailures(failures.warnings.preferredSize, false)}
          {renderFailures(failures.warnings.maxSize, false)}
        </div>
      ) : null}
    </div>
  );
}
