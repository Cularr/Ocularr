import React, { useMemo } from 'react';
import { VolumeType } from 'Series/Series';
import { InputChanged } from 'typings/inputs';
import translate from 'Utilities/String/translate';
import EnhancedSelectInput, {
  EnhancedSelectInputValue,
} from './EnhancedSelectInput';

export interface VolumeTypeSelectInputProps {
  name: string;
  value: string;
  volumeTypes: VolumeType[];
  modalTitle?: string;
  isDisabled?: boolean;
  includeNoChange: boolean;
  includeNoChangeDisabled?: boolean;
  includeMixed: boolean;
  onChange: (payload: InputChanged<string>) => void;
}

function getVolumeTypeHint(volumeCount: number, chapterCount: number) {
  if (!chapterCount) {
    return volumeCount === 1
      ? translate('OneSeason')
      : translate('CountSeasons', { count: volumeCount });
  }

  if (volumeCount === 1) {
    return chapterCount === 1
      ? translate('OneSeasonOneEpisode')
      : translate('OneSeasonCountEpisodes', { chapterCount });
  }

  return chapterCount === 1
    ? translate('CountSeasonsOneEpisode', { volumeCount })
    : translate('CountSeasonsCountEpisodes', { volumeCount, chapterCount });
}

export default function VolumeTypeSelectInput(
  props: VolumeTypeSelectInputProps
) {
  const {
    value,
    volumeTypes,
    includeNoChange,
    includeNoChangeDisabled,
    includeMixed,
    onChange,
  } = props;

  const values = useMemo(() => {
    const result: EnhancedSelectInputValue<string>[] = volumeTypes.map(
      (volumeType) => {
        const volumeCount = volumeType.volumeNumbers.filter(
          (volumeNumber) => volumeNumber > 0
        ).length;
        const { chapterCount } = volumeType;

        return {
          key: volumeType.type,
          value: volumeType.name,
          hint: getVolumeTypeHint(volumeCount, chapterCount),
        };
      }
    );

    if (includeNoChange) {
      result.unshift({
        key: 'noChange',
        value: translate('NoChange'),
        isDisabled: includeNoChangeDisabled,
      });
    }

    if (includeMixed) {
      result.unshift({
        key: 'mixed',
        value: `(${translate('Mixed')})`,
        isDisabled: true,
      });
    }

    return result;
  }, [volumeTypes, includeNoChange, includeNoChangeDisabled, includeMixed]);

  return (
    <EnhancedSelectInput
      {...props}
      value={value}
      values={values}
      onChange={onChange}
    />
  );
}
