import React, { useCallback } from 'react';
import { useSelect } from 'App/Select/SelectContext';
import TableRowCell from 'Components/Table/Cells/TableRowCell';
import TableSelectCell from 'Components/Table/Cells/TableSelectCell';
import TableRowButton from 'Components/Table/TableRowButton';
import { icons, kinds } from 'Helpers/Props';
import { SelectStateInputProps } from 'typings/props';
import translate from 'Utilities/String/translate';
import formatWorkNumber from 'Work/formatWorkNumber';
import Work, { WorkKind } from 'Work/Work';
import Icon from '../../Components/Icon';
import styles from './SelectWorkRow.module.css';

function getWarningMessage(
  isSequentialChapter: boolean,
  absoluteNumber: number | undefined
) {
  const messages = [];

  if (isSequentialChapter && !absoluteNumber) {
    messages.push(translate('ChapterMissingAbsoluteNumber'));
  }

  return messages.join('\n');
}

interface SelectWorkRowProps {
  id: number;
  kind: WorkKind;
  volumeNumber?: number;
  number?: number;
  numberLabel?: string;
  absoluteNumber?: number;
  title?: string;
  releaseDate?: string;
  isSequential: boolean;
  showVolumeNumber: boolean;
  chapterTerm?: string;
  seriesTitle?: string;
  depth: number;
}

function getNumberClassName(depth: number) {
  if (depth > 1) {
    return styles.grandchild;
  }

  return depth === 1 ? styles.child : undefined;
}

function SelectWorkRow({
  id,
  kind,
  volumeNumber,
  number,
  numberLabel,
  absoluteNumber,
  title,
  releaseDate,
  isSequential,
  showVolumeNumber,
  chapterTerm,
  seriesTitle,
  depth,
}: SelectWorkRowProps) {
  const { toggleSelected, useIsSelected } = useSelect<Work>();
  const isSelected = useIsSelected(id);

  const handleSelectedChange = useCallback(
    ({ id, value, shiftKey = false }: SelectStateInputProps) => {
      toggleSelected({
        id,
        isSelected: value,
        shiftKey,
      });
    },
    [toggleSelected]
  );

  const handlePress = useCallback(() => {
    handleSelectedChange({ id, value: !isSelected, shiftKey: false });
  }, [id, isSelected, handleSelectedChange]);

  const isSequentialChapter = isSequential && kind === 'chapter';

  const warningMessage = getWarningMessage(isSequentialChapter, absoluteNumber);

  return (
    <TableRowButton onPress={handlePress}>
      <TableSelectCell
        id={id}
        isSelected={isSelected}
        onSelectedChange={handleSelectedChange}
      />

      <TableRowCell className={getNumberClassName(depth)}>
        {formatWorkNumber(
          { kind, volumeNumber, number, numberLabel },
          showVolumeNumber,
          chapterTerm,
          seriesTitle
        )}
        {warningMessage ? (
          <Icon
            className={styles.warning}
            name={icons.WARNING}
            kind={kinds.WARNING}
            title={warningMessage}
          />
        ) : null}
      </TableRowCell>

      <TableRowCell>{title}</TableRowCell>

      <TableRowCell>{releaseDate}</TableRowCell>
    </TableRowButton>
  );
}

export default SelectWorkRow;
