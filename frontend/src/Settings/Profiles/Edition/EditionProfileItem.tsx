import { useSortable } from '@dnd-kit/react/sortable';
import classNames from 'classnames';
import React, { useCallback, useMemo } from 'react';
import CheckInput from 'Components/Form/CheckInput';
import EnhancedSelectInput from 'Components/Form/Select/EnhancedSelectInput';
import TagInput from 'Components/Form/Tag/TagInput';
import SortableHandle, {
  SortableHandleOption,
} from 'Components/Sortable/SortableHandle';
import { useFilteredLanguages } from 'Language/useLanguages';
import { EnhancedSelectInputChanged, InputChanged } from 'typings/inputs';
import translate from 'Utilities/String/translate';
import {
  getItemName,
  getMonitorName,
  getValueName,
  MONITOR_TYPES,
} from './editionProfileItemNames';
import {
  EditionProfileItemModel,
  EditionProfileMonitor,
} from './useEditionProfiles';
import styles from './EditionProfileItem.module.css';

const EXCLUDED_LANGUAGES = { Any: true, Original: true, Unknown: true };
const TAG_DELIMITERS = ['Tab', 'Enter', ','];
const ORDERING_VALUES = [
  'seriesType',
  'hierarchical',
  'sequential',
  'chronological',
];
const EDITION_VALUES = ['Standard Edition', 'Deluxe', 'Color', 'others'];
const FORMAT_VALUES = ['paperback', 'digital', 'hardcover', 'print', 'others'];

interface ValueTag {
  id: string;
  name: string;
}

interface EditionProfileItemProps extends EditionProfileItemModel {
  index: number;
  isFirst: boolean;
  isLast: boolean;
  onItemChange: (
    index: number,
    change: Partial<EditionProfileItemModel>
  ) => void;
  onMove: (index: number, offset: number) => void;
}

function EditionProfileItem({
  index,
  type,
  allowed,
  monitor,
  values,
  isFirst,
  isLast,
  onItemChange,
  onMove,
}: EditionProfileItemProps) {
  const { ref, handleRef, isDragging } = useSortable({ id: type, index });
  const { data: languages } = useFilteredLanguages(EXCLUDED_LANGUAGES);
  const name = getItemName(type);

  const { tags, tagList } = useMemo(() => {
    const available = {
      ordering: ORDERING_VALUES,
      language: [
        'original',
        'metadata',
        ...languages.map(({ id }) => `${id}`),
        'others',
      ],
      edition: EDITION_VALUES,
      format: FORMAT_VALUES,
      mostVolumes: [],
    }[type];

    const toTag = (value: string): ValueTag => ({
      id: value,
      name:
        type === 'edition' && value !== 'others'
          ? value
          : getValueName(value, languages),
    });

    return {
      tags: values.map(toTag),
      tagList: available.filter((v) => !values.includes(v)).map(toTag),
    };
  }, [type, languages, values]);

  const monitorValues = useMemo(
    () =>
      MONITOR_TYPES.map((key) => ({
        key,
        value: getMonitorName(key),
      })),
    []
  );

  const handleAllowedChange = useCallback(
    ({ value }: InputChanged<boolean>) => {
      onItemChange(index, { allowed: value });
    },
    [index, onItemChange]
  );

  const handleMonitorChange = useCallback(
    ({ value }: EnhancedSelectInputChanged<EditionProfileMonitor>) => {
      onItemChange(index, { monitor: value });
    },
    [index, onItemChange]
  );

  const handleTagAdd = useCallback(
    (tag: ValueTag) => {
      const value = tag.id ?? tag.name.trim();

      if (value && !values.includes(value)) {
        onItemChange(index, { values: [...values, value] });
      }
    },
    [index, values, onItemChange]
  );

  const handleTagDelete = useCallback(
    ({ index: tagIndex }: { index: number }) => {
      onItemChange(index, { values: values.filter((_, i) => i !== tagIndex) });
    },
    [index, values, onItemChange]
  );

  const moveOptions: SortableHandleOption[] = [
    {
      isDisabled: isFirst,
      label: translate('MoveItemUp', { item: name }),
      onPress: () => onMove(index, -1),
    },
    {
      isDisabled: isLast,
      label: translate('MoveItemDown', { item: name }),
      onPress: () => onMove(index, 1),
    },
  ];

  return (
    <div
      ref={ref}
      className={classNames(styles.item, isDragging && styles.isDragging)}
    >
      <label className={styles.nameContainer}>
        <CheckInput
          className={styles.checkInput}
          containerClassName={styles.checkInputContainer}
          name={`${type}.allowed`}
          value={allowed}
          onChange={handleAllowedChange}
        />

        <div className={classNames(styles.name, !allowed && styles.notAllowed)}>
          {name}
        </div>
      </label>

      {type === 'mostVolumes' ? (
        <div className={styles.hint}>{translate('MostVolumesHelpText')}</div>
      ) : (
        <>
          <div className={styles.values}>
            <TagInput
              className={values.length ? styles.valuesInput : undefined}
              name={`${type}.values`}
              tags={tags}
              tagList={tagList}
              allowNew={type === 'edition'}
              delimiters={TAG_DELIMITERS}
              minQueryLength={0}
              placeholder={values.length ? '' : translate('Any')}
              onTagAdd={handleTagAdd}
              onTagDelete={handleTagDelete}
            />
          </div>

          <div className={styles.monitor}>
            <EnhancedSelectInput
              name={`${type}.monitor`}
              value={monitor}
              values={monitorValues}
              onChange={handleMonitorChange}
            />
          </div>
        </>
      )}

      <SortableHandle
        className={styles.dragHandle}
        handleRef={handleRef}
        label={name}
        options={moveOptions}
      />
    </div>
  );
}

export default EditionProfileItem;
