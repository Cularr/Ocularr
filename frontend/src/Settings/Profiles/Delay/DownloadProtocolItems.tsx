import { arrayMove } from '@dnd-kit/helpers';
import { DragDropProvider, DragEndEvent } from '@dnd-kit/react';
import { isSortable } from '@dnd-kit/react/sortable';
import React, { useCallback } from 'react';
import FormInputHelpText from 'Components/Form/FormInputHelpText';
import FormRow from 'Components/Form/FormRow';
import { Failure } from 'typings/pending';
import translate from 'Utilities/String/translate';
import DownloadProtocolItem from './DownloadProtocolItem';
import { DelayProfileItem } from './useDelayProfiles';
import styles from './DownloadProtocolItems.module.css';

interface DownloadProtocolItemsProps {
  items: DelayProfileItem[];
  errors?: Failure[];
  warnings?: Failure[];
  onChange: (items: DelayProfileItem[]) => void;
}

function DownloadProtocolItems({
  items,
  errors = [],
  warnings = [],
  onChange,
}: DownloadProtocolItemsProps) {
  const handleItemChange = useCallback(
    (index: number, change: Partial<DelayProfileItem>) => {
      onChange(
        items.map((item, i) => (i === index ? { ...item, ...change } : item))
      );
    },
    [items, onChange]
  );

  const handleMove = useCallback(
    (index: number, offset: number) => {
      const nextIndex = index + offset;

      if (nextIndex < 0 || nextIndex >= items.length) {
        return;
      }

      onChange(arrayMove(items, index, nextIndex));
    },
    [items, onChange]
  );

  const handleDragEnd = useCallback(
    (event: DragEndEvent) => {
      const { source } = event.operation;

      if (
        event.canceled ||
        !isSortable(source) ||
        source.initialIndex === source.index
      ) {
        return;
      }

      onChange(arrayMove(items, source.initialIndex, source.index));
    },
    [items, onChange]
  );

  return (
    <FormRow layout="stacked">
      <FormInputHelpText text={translate('DownloadProtocolItemsHelpText')} />

      {errors.map((error, index) => {
        return (
          <FormInputHelpText
            key={index}
            text={error.message}
            isError={true}
            isCheckInput={false}
          />
        );
      })}

      {warnings.map((warning, index) => {
        return (
          <FormInputHelpText
            key={index}
            text={warning.message}
            isWarning={true}
            isCheckInput={false}
          />
        );
      })}

      <DragDropProvider onDragEnd={handleDragEnd}>
        <div className={styles.items}>
          {items.map((item, index) => (
            <DownloadProtocolItem
              key={item.protocol}
              {...item}
              index={index}
              isFirst={index === 0}
              isLast={index === items.length - 1}
              onItemChange={handleItemChange}
              onMove={handleMove}
            />
          ))}
        </div>
      </DragDropProvider>
    </FormRow>
  );
}

export default DownloadProtocolItems;
